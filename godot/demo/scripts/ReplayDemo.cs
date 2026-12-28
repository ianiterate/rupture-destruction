namespace Rupture.Demo;

/// <summary>
/// A break recorded and played back with a <see cref="RuptureReplay"/>: key 1 starts recording and sets off the bomb, key 2 runs it
/// backwards (everything is then put back whole), key 3 plays it forwards again at half speed.
/// </summary>
public partial class ReplayDemo : DemoStage
{
    RuptureReplay replay;

    /// <inheritdoc />
    protected override string Keys => "1  Record, and set off the bomb\n2  Stop and rewind\n3  Play it forwards at half speed\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status
    {
        get
        {
            if (replay.IsRecording) return $"Recording: {replay.Duration:0.0} s, {replay.Bodies} bodies";
            if (replay.IsPlaying) return $"Playing back: {replay.Moment:0.0} of {replay.Duration:0.0} s";
            return replay.Duration > 0f ? $"Recorded {replay.Duration:0.0} s" : "Nothing recorded yet";
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        replay = Thing<RuptureReplay>();
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1 && !replay.IsRecording) { replay.Record(); Thing<RuptureCharge>().Explode(); }
        if (key == 2) { replay.Stop(); replay.Rewind(); }
        if (key == 3) { replay.Stop(); replay.Play(0.5f); }
    }
}
