using System.Collections.Generic;
using System.Linq;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>Everything at once: slim towers that knock one another over, a house front of columns, crates, every tool, and a dozer to drive.</summary>
public partial class PlaygroundChapter : Chapter
{
    const float Apart = 6f;

    RuptureBuilding[] towers;

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.6f, 6.2f, 0f), -22f, 4f, 35f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Dozer", "Ball", "Rifle", "Rocket", "Laser", "Saw", "Charge", "Flame", "Wind", "Twister"];

    /// <inheritdoc />
    internal override string Status => $"{towers.Count(one => one.StandingShare > 0.5f)} of {towers.Length} towers stand, {RuptureBuilding.MovingParts} parts on the move";

    /// <inheritdoc />
    protected override void Build()
    {
        towers = Enumerable.Range(0, 3).Select(i => Raise("slim", new Vector3((i - 1) * Apart, 0f, -2.5f))).ToArray();
        Offer("Towers", towers, "safety", "topple_tilt", "topple_turn", "ragged_break", "landing_crack_reach", "debris_below", "piece_life");
        Breaks("Columns", _ => RuptureSamples.Column(), Enumerable.Range(0, 4).Select(i => new Vector3(-7.5f + i * 5f, 0f, 3f)).ToArray(), "toughness", "pieces");
        Breaks("Crates", i => Stock.Crate(0.9f, i + 1), Enumerable.Range(0, 6).Select(i => new Vector3(-3.4f + i % 3 * 1f, i / 3 * 0.9f, 5.6f)).ToArray(), "toughness", "pieces");
        Offer("Knock over the first", () => towers[0].RemoveBox(towers[0].GlobalTransform * new Transform3D(Basis.Identity, new Vector3(1.1f, 1.7f, 0f)), new Vector3(2.4f, 1.6f, 4f)));
    }
}
