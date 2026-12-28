#if TOOLS
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>What a physics step takes with so many parts moving, and what a building takes in memory.</content>
public partial class ImpactRuns
{
    // What one step of the physics engine takes with so many parts moving: four towers come down under one limit after the other.
    async Task Limits(string file)
    {
        var text = new StringBuilder("limit,step_ms,steps\n");
        var building = RuptureSamples.Tower(12);
        building.BakeParts();
        var tower = BenchScene.Of(building);
        building.Free();
        foreach (int limit in new[] { 75, 150, 300, 600, 1200 })
        {
            var stage = new Node3D();
            var limits = new RuptureLimits();
            limits.Set("max_bodies", limit);
            stage.AddChild(limits);
            stage.AddChild(new StaticBody3D { Position = new Vector3(0f, -0.5f, 0f) });
            stage.GetChild(1).AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(400f, 1f, 400f) } });
            for (int i = 0; i < 4; i++) stage.AddChild(tower.Instantiate<RuptureBuilding>());
            for (int i = 0; i < 4; i++) stage.GetChild<Node3D>(2 + i).Position = new Vector3(i * 40f, 0f, 0f);
            AddChild(stage);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            foreach (var one in stage.GetChildren().OfType<RuptureBuilding>()) one.Collapse(1f, 1f);
            double sum = 0;
            int steps = 0;
            for (int i = 0; i < 400; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                if (Rupture.Baked.BakedBuilding.ActiveBodies < 0.9f * limit) continue;
                sum += RuptureLoop.Instance.PhysicsTime;
                steps++;
            }

            text.Append(CultureInfo.InvariantCulture, $"{limit},{sum / Math.Max(1, steps):0.000},{steps}\n");
            RuptureLimits.RestoreAll();
            stage.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        await System.IO.File.WriteAllTextAsync(file, text.ToString());
        GetTree().Quit();
    }

    // What one building takes in memory, each in a run of its own: words are the file to add to, "memory" and a name.
    async Task Memory(string[] words)
    {
        const int Copies = 5;
        var (name, make) = all.First(one => words.Contains(one.Name));
        string scene = OS.GetUserDataDir().PathJoin("memory_run.scn");
        var size = Saved(make(), scene);
        long before = await Used();
        var stage = new Node3D();
        AddChild(stage);
        var tower = ResourceLoader.Load<PackedScene>(scene, cacheMode: ResourceLoader.CacheMode.Ignore);
        long[] used = new long[3];
        for (int i = 0; i < Copies; i++)
        {
            var one = tower.Instantiate<RuptureBuilding>();
            one.Position = new Vector3(i * 60f, 0f, 0f);
            stage.AddChild(one);
            if (i == 0) used[0] = await Used();
        }

        used[1] = await Used();
        stage.GetChild<RuptureBuilding>(0).Collapse(1f, 2f);
        for (int i = 0; i < 200; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        used[2] = await Used();
        long copy = (used[1] - used[0]) / (Copies - 1);
        await System.IO.File.AppendAllTextAsync(words[0], string.Create(CultureInfo.InvariantCulture, $"{name},{size.pieces},{size.storedCorners},{used[0] - before - copy},{copy},{used[2] - used[1]}\n"));
        GetTree().Quit();
    }

    static Rupture.Editor.ImpactSize Saved(RuptureBuilding building, string scene)
    {
        building.BakeParts();
        ResourceSaver.Save(BenchScene.Of(building), scene, ResourceSaver.SaverFlags.Compress);
        var size = Rupture.Editor.ImpactSize.OfBake(building.Structure.Read());
        building.Free();
        return size;
    }

    // The engine's memory, the scripts' and the graphics card's.
    async Task<long> Used()
    {
        for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
#pragma warning disable S1215 // On purpose.
        for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
#pragma warning restore S1215
        return (long)OS.GetStaticMemoryUsage() + GC.GetTotalMemory(false) + (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed);
    }
}
#endif
