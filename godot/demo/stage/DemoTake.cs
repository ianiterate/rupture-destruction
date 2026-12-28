using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// Plays a demo by itself, for a check or a film. After "--" on the command line: --press "50:1 200:3" presses key 1 in physics
/// step 50 and key 3 in step 200, --fire "50:0,2,0" fires a slug at a point, --use "50:0,2,0" uses the demo's own tool there, --view "yaw,pitch,distance" and --look "x,y,z" move the
/// camera, --steps n ends it, --shots folder saves every frame, --say n prints the status every so many steps.
/// </summary>
sealed class DemoTake
{
    readonly DemoStage stage;
    readonly List<(int step, int key)> presses = new();
    readonly List<(int step, Vector3 at)> shots = new(), uses = new();
    string folder;
    int step, last, says;

    DemoTake(DemoStage stage) => this.stage = stage;

    /// <summary>What the command line asks for; null if it asks for nothing.</summary>
    /// <param name="stage">The demo.</param>
    internal static DemoTake Asked(DemoStage stage)
    {
        var given = OS.GetCmdlineUserArgs();
        if (given.Length == 0) return null;
        var take = new DemoTake(stage);
        for (int i = 0; i + 1 < given.Length; i += 2) take.Take(given[i], given[i + 1]);
        return take;
    }

    void Take(string what, string value)
    {
        switch (what)
        {
            case "--press": foreach (var one in value.Split(' ')) presses.Add((Whole(one.Split(':')[0]), Whole(one.Split(':')[1]))); break;
            case "--fire": foreach (var one in value.Split(' ')) shots.Add((Whole(one.Split(':')[0]), Point(one.Split(':')[1]))); break;
            case "--use": foreach (var one in value.Split(' ')) uses.Add((Whole(one.Split(':')[0]), Point(one.Split(':')[1]))); break;
            case "--view": (stage.Yaw, stage.Pitch, stage.Distance) = Point(value); break;
            case "--look": stage.LookAtPoint = Point(value); break;
            case "--steps": last = Whole(value); break;
            case "--say": says = Whole(value); break;
            case "--shots": folder = value; break;
            default: GD.PushWarning($"{what} means nothing to a demo"); break;
        }
    }

    static int Whole(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    static Vector3 Point(string text)
    {
        var parts = text.Split(',');
        return new Vector3(parts[0].ToFloat(), parts[1].ToFloat(), parts[2].ToFloat());
    }

    /// <summary>A physics step begins.</summary>
    internal void Step()
    {
        step++;
        foreach (var (at, key) in presses) if (at == step) stage.Press(key);
        foreach (var (at, target) in shots) if (at == step) stage.FireAt(target);
        foreach (var (at, target) in uses) if (at == step) stage.Use(target);
    }

    /// <summary>A frame is ready to be drawn.</summary>
    /// <param name="status">What the demo says of itself.</param>
    internal void Drawn(string status)
    {
        if (says > 0 && step % says == 0) GD.Print($"{step}: {status} [{RuptureLoop.Instance?.StepTime:F1} ms a step, {RuptureLoop.Instance?.FrameTime:F1} ms a frame, physics {RuptureLoop.Instance?.PhysicsTime:F1} ms]");
        if (folder != null && step > 0)
        {
            RenderingServer.ForceDraw(false);
            stage.GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/f_{step:0000}.jpg", 0.92f);
        }

        if (last > 0 && step >= last) stage.GetTree().Quit();
    }
}
