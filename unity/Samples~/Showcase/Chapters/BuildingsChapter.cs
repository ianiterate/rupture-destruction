using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The brick house: knock holes in it, cut its supports, bring it down.</summary>
    public sealed class BuildingsChapter : Chapter
    {
        BakedBuilding house;

        /// <inheritdoc />
        internal override View View => new(new Vector3(1.4f, 6.2f, 0f), -33f, -3.4f, 33f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Ball", "Rifle", "Rocket", "Laser", "Saw", "Flame", "Charge" };

        /// <inheritdoc />
        internal override string Status => $"Standing {house.StandingShare:P0}";

        /// <inheritdoc />
        private protected override void Build()
        {
            house = Raise("Brick house", Vector3.zero);
            Offer("Brick house", house, "largeToSmall", "looseBricksFall", "safety", "raggedBreak", "chunkSize", "giveWayTime", "landingCrackReach", "pieceLife", "strain");
            Does("Cut the ground floor", () => TakeOut(house, new Vector3(0f, 1.2f, -3f), new Vector3(14f, 0.8f, 7f)));
            Does("Bring it down", () => house.Collapse(1f, 2.5f, CollapseOrder.BottomUp, 1));
            Does("From the top", () => house.Collapse(1f, 3.5f, CollapseOrder.TopDown, 1));
        }
    }
}
