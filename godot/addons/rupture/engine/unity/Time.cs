using System;
using Godot;

namespace UnityEngine;

public static class Time
{
    static readonly bool IsFilm = Engine.GetWriteMoviePath().Length > 0;
    const float Microseconds = 1e6f;    // in a second
    static ulong last;

    public static float fixedDeltaTime = 0.02f, deltaTime = 0.02f, time;
    /// <summary>How long the frame really took, s.</summary>
    public static float unscaledDeltaTime { get; private set; } = 0.02f;
    public static float timeScale { get => (float)Engine.TimeScale; set => Engine.TimeScale = value; }
    /// <summary>The most game time one frame may take, s: in Godot, so many physics steps.</summary>
    public static float maximumDeltaTime
    {
        get => Engine.MaxPhysicsStepsPerFrame * fixedDeltaTime;
        set => Engine.MaxPhysicsStepsPerFrame = Math.Max(1, (int)(value / fixedDeltaTime + 1e-3f));
    }
    /// <summary>The time of all physics steps so far together, s. (Summed: in slow motion Godot makes the steps shorter, not fewer.)</summary>
    public static double fixedTimeAsDouble { get; private set; }
    public static float fixedTime => (float)fixedTimeAsDouble;
    /// <summary>By the clock, however fast the game runs, s.</summary>
    public static float unscaledTime => realtimeSinceStartup;
    public static float realtimeSinceStartup => Godot.Time.GetTicksUsec() / Microseconds;
    public static int frameCount;

    /// <summary>Whether the physics steps take no time now: a time scale of 0.</summary>
    internal static bool StandsStill { get; private set; }

    /// <summary>A physics step begins.</summary>
    /// <returns>False: the game's time stands still, and nothing happens in it.</returns>
    internal static bool Step(double delta)
    {
        StandsStill = delta <= 0.0;
        if (StandsStill) return false;
        fixedDeltaTime = (float)delta;
        return true;
    }

    /// <summary>What the last step brought has been told: it is now the time of this one.</summary>
    /// <param name="delta">How long a step is, s.</param>
    internal static void Pass(double delta)
    {
        fixedTimeAsDouble += delta;
        time = fixedTime;
    }

    /// <summary>A frame begins.</summary>
    internal static void Frame(float delta)
    {
        ulong now = Godot.Time.GetTicksUsec();
        float paced = Engine.TimeScale > 0.0 ? delta / (float)Engine.TimeScale : 0f;
        // (Told to make every frame as long as the last, for a film or a test, the engine does not go by the clock: it says that
        // more time went by than did.)
        unscaledDeltaTime = IsFilm || last == 0UL ? paced : Math.Max(paced, (now - last) / Microseconds);
        last = now;
        deltaTime = delta;
        frameCount++;
    }
}
