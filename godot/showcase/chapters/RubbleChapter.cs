using System.Collections.Generic;
using Godot;
using Rupture.Baked;

namespace Rupture.Showcase;

/// <summary>A tower to bring down, with what a collapse leaves in the air and on the ground, and what keeps it within bounds.</summary>
public partial class RubbleChapter : Chapter
{
    const float Seconds = 2.6f;

    RuptureBuilding tower;

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.9f, 6.6f, 0f), -28f, 4f, 35f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Charge", "Ball", "Rocket", "Laser", "Take away"];

    /// <inheritdoc />
    internal override string Status => $"{tower.StandingShare:P0} stands, {RuptureBuilding.MovingParts} parts on the move";

    /// <inheritdoc />
    protected override void Build()
    {
        tower = Raise("tower", Vector3.Zero);
        Offer("Tower", tower, "rubble_breaks", "large_to_small", "safety", "landing_crack_reach", "split_above", "crush_above", "debris_below", "ragged_break", "piece_life");
        Offer("Dust", Common.Dust, "colour", "per_cubic_metre", "most_per_break", "per_blast", "most_in_the_air", "none_below");
        Offer("Small rubble", Common.Debris, "capacity", "reserve", "bounce", "friction", "sink_time", "shadow_distance");
        Offer("Sound", Common.Sounds.Breaks, "volume", "full_at", "silent_below", "pitch_spread", "voices", "gap", "range");
        Offer("Limits", Common.Limits, "max_bodies", "max_settled", "rubble_mass", "adapt_bodies", "physics_share", "frame_rate_to_keep", "freeze_behind", "remove_behind");
        Offer("Bring it down", () => tower.Collapse(1f, Seconds, CollapseOrder.BottomUp, 1));
        Offer("From the top", () => tower.Collapse(1f, Seconds * 1.4f, CollapseOrder.TopDown, 1));
        Offer("Take its foot away", () => tower.RemoveBox(tower.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0f, 1.6f, 2.4f)), new Vector3(14f, 1.2f, 6.4f)));
    }
}
