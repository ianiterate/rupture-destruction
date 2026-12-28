using System;
using System.Diagnostics;
using Godot;

namespace Rupture.Bench;

/// <summary>
/// Lets the game's time move one physics step every frame, however long the frame takes: every run then does the same work, and two
/// runs differ only in how long that took. No frame waits for the screen. All is put back when it is disposed.
/// </summary>
sealed class BenchClock : IDisposable
{
    // Godot makes a physics step as long as the time scale over the steps a second. With both this many times larger a step is as long
    // as it was, but due so soon that there is always one; and no frame may have more than one.
    const int Rush = 200;
    // Every frame is drawn, but only so often one is put on the screen: a screen that is asked for more holds up the game.
    const double ShownEvery = 1.0 / 25.0;       // s

    readonly int steps = Engine.PhysicsTicksPerSecond, most = Engine.MaxPhysicsStepsPerFrame, frames = Engine.MaxFps;
    readonly double scale = Engine.TimeScale;
    readonly bool draws = RenderingServer.RenderLoopEnabled;
    long shown = Stopwatch.GetTimestamp();
    readonly DisplayServer.VSyncMode sync = DisplayServer.WindowGetVsyncMode();

    /// <summary>Initializes a new instance of the <see cref="BenchClock"/> class: from now on.</summary>
    internal BenchClock()
    {
        StepSeconds = 1f / steps;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        Engine.PhysicsTicksPerSecond = steps * Rush;
        RenderingServer.RenderLoopEnabled = false;
        Go();
    }

    /// <summary>How long a physics step is, s.</summary>
    internal float StepSeconds { get; }

    /// <summary>The game's time stands still.</summary>
    internal static void Hold() => Engine.TimeScale = 0.0;

    /// <summary>It goes on.</summary>
    internal static void Go() => Engine.TimeScale = Rush;

    /// <summary>The end of a frame, after all else had its turn in it: it is drawn, and the next one has one physics step again.</summary>
    /// <param name="delta">What the frame took of the game's time, s.</param>
    internal void Draw(double delta)
    {
        Engine.MaxPhysicsStepsPerFrame = 1;
        bool shows = Stopwatch.GetElapsedTime(shown).TotalSeconds >= ShownEvery;
        if (shows) shown = Stopwatch.GetTimestamp();
        RenderingServer.ForceDraw(shows, delta);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Engine.PhysicsTicksPerSecond = steps;
        Engine.MaxPhysicsStepsPerFrame = most;
        Engine.MaxFps = frames;
        Engine.TimeScale = scale;
        RenderingServer.RenderLoopEnabled = draws;
        DisplayServer.WindowSetVsyncMode(sync);
    }
}
