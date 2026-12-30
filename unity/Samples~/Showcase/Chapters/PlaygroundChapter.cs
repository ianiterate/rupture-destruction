using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Everything at once: slim towers that knock one another over, a house front of columns, crates, every tool, and a dozer to drive.</summary>
    public sealed class PlaygroundChapter : Chapter
    {
        const float Apart = 6f;

        BakedBuilding[] towers;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.6f, 6.2f, 0f), -22f, 4f, 35f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Dozer", "Ball", "Rifle", "Rocket", "Laser", "Saw", "Charge", "Flame", "Wind", "Twister" };

        /// <inheritdoc />
        internal override string Status => $"{towers.Count(one => one.StandingShare > 0.5f)} of {towers.Length} towers stand, {BakedBuilding.ActiveBodies} parts on the move";

        /// <inheritdoc />
        private protected override void Build()
        {
            towers = Enumerable.Range(0, 3).Select(i => Raise("Slim tower", new Vector3((i - 1) * Apart, 0f, 2.5f))).ToArray();
            Offer("Towers", towers, "safety", "raggedBreak", "landingCrackReach", "debrisBelow", "toppleTilt", "toppleTurn", "pieceLife");
            Breaks("Columns", _ => Stock.Column(), Enumerable.Range(0, 4).Select(i => new Vector3(-7.5f + i * 5f, 0f, -3f)).ToArray(), "toughness", "pieces");
            Breaks("Crates", i => Stock.Crate(0.9f, i + 1), Enumerable.Range(0, 6).Select(i => new Vector3(-3.4f + i % 3 * 1f, i / 3 * 0.9f, -5.6f)).ToArray(), "toughness", "pieces");
            Does("Knock over the first", () => TakeOut(towers[0], new Vector3(1.1f, 1.7f, 0f), new Vector3(2.4f, 1.6f, 4f)));
        }
    }
}
