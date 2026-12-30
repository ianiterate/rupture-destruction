#if TOOLS
using System;
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

/// <summary>Bakes and previews the open scene's building through Rupture's own panel, and takes pictures of the editor.</summary>
[Tool]
public partial class CheckPlugin : EditorPlugin
{
    static readonly string folder = System.Environment.GetEnvironmentVariable("RUPTURE_CHECK");

    /// <inheritdoc />
    public override void _EnterTree() { if (!string.IsNullOrEmpty(folder)) _ = Check(); }

    async Task Check()
    {
        try
        {
            await Wait(6);
            string what = System.Environment.GetEnvironmentVariable("RUPTURE_CHECK_WHAT");
            if (what == "menu") { await Menu(); return; }
            if (what == "bench") { await Bench(); return; }
            if (what == "dock") { await Dock(); return; }
            if (what == "heat") { await Heat(); return; }
            if (what == "play") { await Playing(); return; }
            if (what == "updates") { await Updates(); return; }
            if (what == "handles") { await Handles(); return; }
            if (Building() is not { } building) { await Tools(); return; }
            EditorInterface.Singleton.GetSelection().AddNode(building);
            EditorInterface.Singleton.EditNode(building);
            var eye = EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D();
            eye.LookAtFromPosition(new Vector3(-17f, 11f, 21f), new Vector3(0f, 5.5f, 0f));
            await Wait(2); Shoot("1_before");
            var panel = Find<BakePanel>(EditorInterface.Singleton.GetInspector()) ?? throw new InvalidOperationException("the inspector has no Rupture panel");
            panel.Bake();
            await Wait(2); Shoot("2_baked");
            GD.Print("CHECK baked: ", building.Structure.ResourcePath, " | ", building.Structure.Summary);
            panel.Preview(0.6f);
            await Wait(1); Shoot("3_apart");
            GD.Print("CHECK saved during a look: ", EditorInterface.Singleton.SaveScene(), ", parts hidden in the file: ", FileAccess.GetFileAsString(building.GetTree().EditedSceneRoot.SceneFilePath).Contains("visible = false"));
            panel.Preview(0f);
            await Wait(1); Shoot("4_after");
            await Loads(building);
            foreach (var fold in EditorInterface.Singleton.GetInspector().FindChildren("*", "EditorInspectorSection", true, false)) if ((bool)fold.Call("has_method", "unfold")) fold.Call("unfold");
            await Wait(1); Shoot("5_settings");
            GD.Print("CHECK saved: ", EditorInterface.Singleton.SaveScene());
        }
        catch (Exception e) { GD.PrintErr("CHECK failed: " + e); }
        finally { GetTree().Quit(); }
    }

    static RuptureBuilding Building()
    {
        foreach (var child in EditorInterface.Singleton.GetEditedSceneRoot().GetChildren()) if (child is RuptureBuilding one) return one;
        return null;
    }

    // What its parts carry, whole and with two columns of the ground floor clicked away.
    async Task Loads(RuptureBuilding building)
    {
        Variant strain = building.Get("strain"), safety = building.Get("safety");
        building.Set("strain", true);
        await Wait(1); Shoot("6_loads");
        var panel = Find<LoadPanel>(EditorInterface.Singleton.GetInspector());
        GD.Print("CHECK loads: ", panel.Says);
        panel.Picking = true;
        foreach (float x in building.Name == "House" ? new[] { -6f, -2f } : new[] { -7.5f, -2.5f })
        {
            var from = new Vector3(x, 1.6f, 30f);
            GD.Print("CHECK picked: ", panel.Pick(from, Vector3.Forward), " ", panel.Says);
        }

        await Wait(1); Shoot("7_without_two");
        building.Set("safety", 6f);
        await Wait(1); GD.Print("CHECK safer: ", panel.Says);
        building.Set("safety", safety);
        building.Set("strain", false);
        await Wait(1); GD.Print("CHECK without strain: ", panel.Says);
        building.Set("strain", strain);
    }

    // The pieces of every object of the scene.
    async Task Objects(RuptureObject one)
    {
        EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D().LookAtFromPosition(one.GlobalPosition + new Vector3(1.5f, 3f, 7f), one.GlobalPosition + new Vector3(0f, 1.6f, 0f));
        foreach (float share in new[] { 0.2f, 0.6f })
        {
            await Wait(0.5);
            var panel = Find<ObjectPanel>(EditorInterface.Singleton.GetInspector());
            panel.Preview(share);
            await Wait(0.5); Shoot($"object_{one.Name}_{share * 10f:0}");
            GD.Print($"CHECK {one.Name}: ", panel.Says);
            panel.Preview(0f);
        }
    }

    // A scene without the house: only how it looks in the editor, with its first tool or its objects selected.
    async Task Tools()
    {
        foreach (var child in EditorInterface.Singleton.GetEditedSceneRoot().GetChildren())
        {
            if (child is not RuptureObject one) continue;
            EditorInterface.Singleton.GetSelection().Clear();
            EditorInterface.Singleton.GetSelection().AddNode(one);
            EditorInterface.Singleton.EditNode(one);
            await Objects(one);
        }

        foreach (var child in EditorInterface.Singleton.GetEditedSceneRoot().GetChildren())
            if (child is RuptureTool tool) { EditorInterface.Singleton.GetSelection().AddNode(tool); EditorInterface.Singleton.EditNode(tool); break; }
        EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D().LookAtFromPosition(new Vector3(0f, 14f, 30f), new Vector3(0f, 3f, 0f));
        await Wait(2); Shoot("tools");
    }

    static T Find<T>(Node under)
        where T : Node
    {
        if (under is T found) return found;
        foreach (var child in under.GetChildren(true)) if (Find<T>(child) is { } below) return below;
        return null;
    }

    async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    static void Shoot(string name) => EditorInterface.Singleton.GetBaseControl().GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
}
#endif
