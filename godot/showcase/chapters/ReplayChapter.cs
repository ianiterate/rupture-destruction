using System.Collections.Generic;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>A small building, blown up and seen again: forwards, slowly, backwards, or at any moment that is drawn to.</summary>
public partial class ReplayChapter : Chapter
{
    readonly RuptureCharge charge = new() { Name = "Charge", Position = new Vector3(-2.4f, 1.1f, 0.6f) };
    readonly Explosion look = new();
    RuptureBuilding building;

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.9f, 4f, 0f), -26f, 5f, 26f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Rocket", "Ball", "Charge"];

    /// <inheritdoc />
    internal override bool ShowsReplay => true;

    /// <inheritdoc />
    internal override string Status => $"{Common.Replay.Bodies} bodies and pieces in the recording";

    /// <inheritdoc />
    protected override void Build()
    {
        building = Sample("building", new Transform3D(Basis.Identity, new Vector3(-2f, 0f, 0f)));
        Breaks("Columns", _ => RuptureSamples.Column(), [new(5f, 0f, 1.8f), new(7.4f, 0f, -0.6f)], "pieces", "toughness");
        Offer("Recorder", Common.Replay, "rate", "longest", "keep_last", "record_dust", "restore_after_rewind", "ignore_time_scale");
        Offer("Building", building, "large_to_small", "safety", "ragged_break", "landing_crack_reach", "piece_life");
        charge.Set("energy", 1.4e7f);
        charge.Set("radius", 5f);
        AddChild(charge);
        AddChild(look);
        Offer("Charge inside", charge, "energy", "radius", "falloff", "delay");
        charge.Exploded += _ =>
        {
            look.At(charge.GlobalPosition, charge.Radius);
            Common.Eye.Shake(1f);
        };
        Offer("Blow it up", charge.Explode);
    }
}
