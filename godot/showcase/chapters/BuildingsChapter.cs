using System.Collections.Generic;
using Godot;
using Rupture.Baked;

namespace Rupture.Showcase;

/// <summary>The brick house: knock holes in it, cut its supports, bring it down.</summary>
public partial class BuildingsChapter : Chapter
{
    RuptureBuilding house;

    /// <inheritdoc />
    internal override View View => new(new Vector3(1.4f, 6.2f, 0f), -33f, -3.4f, 33f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Ball", "Rifle", "Rocket", "Laser", "Saw", "Flame", "Charge"];

    /// <inheritdoc />
    internal override string Status => $"Standing {house.StandingShare:P0}";

    /// <inheritdoc />
    protected override void Build()
    {
        house = (RuptureBuilding)Lend("house", Vector3.Zero, "House")[0];
        house.Set("large_to_small", true);
        Offer("Brick house", house, "large_to_small", "safety", "give_way_time", "ragged_break", "landing_crack_reach", "chunk_size", "piece_life", "strain");
        Offer("Cut the ground floor", () => house.RemoveBox(house.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0f, 1.2f, 3f)), new Vector3(14f, 0.8f, 7f)));
        Offer("Bring it down", () => house.Collapse(1f, 2.5f, CollapseOrder.BottomUp, 1));
        Offer("From the top", () => house.Collapse(1f, 3.5f, CollapseOrder.TopDown, 1));
    }
}
