using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>Time: how fast it goes, whether it stands still, and the way back. All that happens is recorded, so it can always be run backwards.</summary>
public partial class Times : Node
{
    const float Shortest = 0.1f;    // s: there is nothing to show of less

    const float Back = 2f;      // how many times faster it runs backwards

    double speed = 1.0;
    bool back;

    /// <summary>What it records with.</summary>
    internal RuptureReplay Replay { get; init; }

    /// <summary>Everything stands again: what was thrown has to go.</summary>
    internal event Action Restored;

    /// <summary>How fast it goes: 1 as it is.</summary>
    internal double Speed
    {
        get => speed;
        set => Go(value);
    }

    void Go(double fast)
    {
        speed = fast;
        if (!Stands) Engine.TimeScale = fast;
    }

    /// <summary>Whether it stands still.</summary>
    internal bool Stands => GetTree().Paused;

    /// <summary>Whether it runs backwards.</summary>
    internal bool RunsBack => back;

    /// <inheritdoc />
    public override void _Ready() => Replay.Finished += Over;

    /// <summary>Time stands still, or goes on.</summary>
    /// <param name="still">Which.</param>
    internal void Stand(bool still) => GetTree().Paused = still;

    /// <summary>Records from now on, from nothing.</summary>
    internal void Begin()
    {
        back = false;
        Replay.Forget();
        Replay.Record();
    }

    /// <summary>Runs all of it backwards, until everything stands. Asked for again on the way: it is put back at once.</summary>
    internal void Rewind()
    {
        if (back) { PutBack(); return; }
        Stand(false);
        Replay.Stop();
        if (Replay.Duration < Shortest) { PutBack(); return; }
        back = true;
        Replay.Rewind(Back);
    }

    /// <summary>Plays what was recorded. At its end everything goes on from how it was.</summary>
    /// <param name="fast">1 as it went; below 0 backwards.</param>
    internal void Play(float fast)
    {
        Stand(false);
        if (fast < 0f) { Rewind(); return; }
        if (!Hold()) return;
        // (From its start, unless it was drawn to somewhere in between.)
        if (Replay.PlaySpeed != 0f || Replay.Moment > Replay.Duration - 0.05f) Replay.Moment = 0f;
        Replay.PlaySpeed = fast;
    }

    /// <summary>Shows a moment of what was recorded, and stays there.</summary>
    /// <param name="moment">s from its start.</param>
    internal void Seek(float moment)
    {
        if (!Hold()) return;
        Replay.PlaySpeed = 0f;
        Replay.Moment = Mathf.Min(moment, Replay.Duration - 0.02f);
    }

    // It is shown now, and no longer recorded.
    bool Hold()
    {
        if (back || Replay.Duration < Shortest) return false;
        if (Replay.IsPlaying) return true;
        Replay.Stop();
        Replay.Play(1f);
        return true;
    }

    /// <summary>A tool is used: what is shown makes way for what is there, and is recorded again.</summary>
    internal void Wake()
    {
        if (back || Replay.IsRecording) return;
        if (Replay.IsPlaying) { (Replay.PlaySpeed, Replay.Moment) = (1f, Replay.Duration); return; }
        Begin();
    }

    void Over(bool backwards) { if (back && backwards) Callable.From(PutBack).CallDeferred(); }

    /// <summary>Puts everything back at once.</summary>
    internal void PutBack()
    {
        Stand(false);
        if (back) Replay.Stop();
        Replay.Forget();
        RuptureLimits.RestoreAll();
        Restored?.Invoke();
        Begin();
    }
}
