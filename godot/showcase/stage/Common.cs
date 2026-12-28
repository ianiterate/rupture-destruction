using Godot;

namespace Rupture.Showcase;

/// <summary>What every chapter shares: Rupture's dust, small rubble, bullet marks, limits and recorder, and the camera.</summary>
public partial class Common : Node3D
{
    /// <summary>The camera.</summary>
    internal Eye Eye { get; init; }

    /// <summary>Something is about to happen by the player's hand.</summary>
    internal event System.Action Stirred;

    /// <summary>Tells of it.</summary>
    internal void Stir() => Stirred?.Invoke();

    /// <summary>The dust.</summary>
    internal RuptureDustCloud Dust { get; } = new() { Name = "Dust" };

    /// <summary>The small rubble.</summary>
    internal RuptureSmallDebris Debris { get; } = new() { Name = "SmallRubble" };

    /// <summary>The bullet marks.</summary>
    internal RuptureBulletMarks Marks { get; } = new() { Name = "BulletMarks" };

    /// <summary>How much there may be of it all.</summary>
    internal RuptureLimits Limits { get; } = new() { Name = "Limits" };

    /// <summary>What is heard.</summary>
    internal Sounds Sounds { get; } = new() { Name = "Sounds" };

    /// <summary>It records all that happens, for the rewind.</summary>
    internal RuptureReplay Replay { get; } = new() { Name = "Replay" };

    /// <inheritdoc />
    public override void _Ready()
    {
        Replay.Set("keep_last", true);
        Replay.Set("longest", 30f);
        Replay.Set("ignore_time_scale", false);
        foreach (var one in new Node[] { Dust, Debris, Marks, Limits, Sounds, Replay }) AddChild(one);
    }
}
