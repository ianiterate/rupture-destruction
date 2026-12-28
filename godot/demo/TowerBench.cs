using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Godot;
using Rupture.Baked;

namespace Rupture.Demo;

/// <summary>
/// One baked tower, its front columns taken out after a second. After "--": --tower file, --steps n, --out times.csv,
/// --shots folder (a picture for each step), --reach m (how far a landing cracks the tower; 0: over its whole height),
/// --merge 0 (every shape in a draw of its own), --life s and --life-below kg (small loose pieces leave after a while).
/// </summary>
public partial class TowerBench : Node3D
{
    const int Hit = 50;
    const string Tower = "res://demo/tower/tower.bin";
    BakedBuilding tower;
    Camera3D eye;
    string shots, times;
    int steps = 600, n;
    long last, drawn;
    double told;       // ms, that the physics engine took to tell what it did, before the step begins
    bool blow;
    readonly StringBuilder said = new("step,scripts,physics,draw,work,gpu,frame,active,standing,debris\n");

    static double Ms(long t) => t * 1000.0 / Stopwatch.Frequency;

    /// <inheritdoc />
    public override void _Ready()
    {
        var asked = new Dictionary<string, string>();
        var words = OS.GetCmdlineUserArgs();
        for (int i = 0; i + 1 < words.Length; i += 2) asked[words[i]] = words[i + 1];
        shots = asked.GetValueOrDefault("--shots"); times = asked.GetValueOrDefault("--out");
        if (asked.TryGetValue("--steps", out var s)) steps = int.Parse(s, CultureInfo.InvariantCulture);

        Stage();
        RuptureLoop.Need(this);

        long from = Stopwatch.GetTimestamp();
        var baked = UnityTower.Open(ProjectSettings.GlobalizePath(asked.GetValueOrDefault("--tower", Tower)));
        UnityEngine.Loop.Hold();
        tower = new UnityEngine.GameObject("Tower").AddComponent<BakedBuilding>();
        baked.Set(tower);
        tower.structure = baked.Structure;
        tower.mergeDraws = asked.GetValueOrDefault("--merge", "1") == "1";
        tower.pieceLife = float.Parse(asked.GetValueOrDefault("--life", "0"), CultureInfo.InvariantCulture);
        tower.pieceLifeBelow = float.Parse(asked.GetValueOrDefault("--life-below", "50"), CultureInfo.InvariantCulture);
        tower.landingCrackReach = float.Parse(asked.GetValueOrDefault("--reach", "6"), CultureInfo.InvariantCulture);
        UnityEngine.Loop.Release();
        UnityEngine.Physics.SyncTransforms();
        GD.Print($"tower: {tower.structure.elements.Length} elements, {tower.structure.pieceCount} pieces, {tower.structure.totalMass / 1000f:F0} t, ready in {Ms(Stopwatch.GetTimestamp() - from):F0} ms");
        ProcessPhysicsPriority = -1001; ProcessPriority = 1001;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        RenderingServer.FramePostDraw += () => drawn = Stopwatch.GetTimestamp();
    }

    void Stage()
    {
        var sky = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.35f, 0.5f, 0.72f), SkyHorizonColor = new Color(0.75f, 0.8f, 0.85f), GroundHorizonColor = new Color(0.75f, 0.8f, 0.85f), GroundBottomColor = new Color(0.4f, 0.4f, 0.38f) } },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.8f, TonemapMode = Godot.Environment.ToneMapper.Aces,
        };
        AddChild(new WorldEnvironment { Environment = sky });
        var sun = new DirectionalLight3D { ShadowEnabled = System.Environment.GetEnvironmentVariable("NOSHADOW") == null, LightEnergy = 1.3f, LightColor = new Color(1f, 0.95f, 0.87f), DirectionalShadowMaxDistance = 140f };
        AddChild(sun); sun.LookAtFromPosition(default, new Vector3(-0.321f, -0.766f, 0.557f));      // (as in Unity's own new scene)
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(400f, 400f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.42f, 0.4f), Roughness = 1f } });
        var ground = new StaticBody3D { Position = new Vector3(0f, -0.5f, 0f) };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(400f, 1f, 400f) } });
        AddChild(ground);
        eye = new Camera3D { Fov = 60f, Far = 600f };
        AddChild(eye);
        eye.LookAtFromPosition(new Vector3(-48f, 20f, -58f), new Vector3(-2f, 14f, -10f));
        eye.MakeCurrent();
    }

    // (Its turn is just before Rupture's own: what is taken away here falls in this step.)
    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        n++;
        told = drawn == 0 ? 0 : Ms(Stopwatch.GetTimestamp() - drawn);
        blow = n == Hit;
        if (blow) UnityEngine.Physics.Direct = GetWorld3D().DirectSpaceState;
        if (blow) tower.RemoveBox(new UnityEngine.Vector3(0f, 1.7f, -3f), UnityEngine.Quaternion.identity, new UnityEngine.Vector3(7f, 0.9f, 2.2f));
    }

    // (After Rupture's own turn, which draws what is loose.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        long now = Stopwatch.GetTimestamp();
        var loop = RuptureLoop.Instance;
        if (n > 0 && times != null)
        {
            // What was done, not how long it took: a screen that holds frames back changes nothing in it. Drawing is that of the frame before.
            var view = GetViewport().GetViewportRid();
            double scripts = told + loop.StepTime + loop.FrameTime, draw = RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu();
            said.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1:F3},{2:F3},{3:F3},{4:F3},{5:F3},{6:F3},{7},{8},{9}", n, scripts, loop.PhysicsTime, draw, scripts + loop.PhysicsTime + draw,
                RenderingServer.ViewportGetMeasuredRenderTimeGpu(view), last == 0 ? 0 : Ms(now - last), BakedBuilding.ActiveBodies, tower.StandingPieces, RuptureDebris.Active));
        }
        last = now;
        if (shots != null && n > 0) Shoot();
        if (n < steps) return;
        GD.Print(tower.Census());
        GD.Print(RupturePerf.Totals());
        if (times != null) System.IO.File.WriteAllText(times, said + "# " + tower.Census() + "\n# " + RupturePerf.Totals() + "\n");
        GetTree().Quit();
    }

    void Shoot()
    {
        RenderingServer.ForceDraw(false);
        GetViewport().GetTexture().GetImage().SaveJpg($"{shots}/f_{n:0000}.jpg", 0.92f);
    }
}
