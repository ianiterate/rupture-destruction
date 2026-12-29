using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A tower to bring down, with what a collapse leaves in the air and on the ground, and what keeps it within bounds.</summary>
    public sealed class RubbleChapter : Chapter
    {
        const float Seconds = 2.6f;

        BakedBuilding tower;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.9f, 6.6f, 0f), -28f, 4f, 35f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Charge", "Ball", "Rocket", "Laser", "Take away" };

        /// <inheritdoc />
        internal override string Status => $"{tower.StandingShare:P0} stands, {BakedBuilding.ActiveBodies} parts on the move";

        /// <inheritdoc />
        private protected override void Build()
        {
            tower = Raise("Tower", Vector3.zero);
            Offer("Tower", tower, "rubbleBreaks", "largeToSmall", "safety", "landingCrackReach", "splitAbove", "crushAbove", "debrisBelow", "raggedBreak", "pieceLife");
            Offer("Dust", Common.Dust, "colour", "perCubicMetre", "mostPerBreak", "perBlast", "noneBelow");
            Offer("Small rubble", Common.Debris, "capacity", "reserve", "bounce", "friction", "sinkTime", "shadowDistance");
            Offer("Rubble at rest", RubbleField.Instance, "maxTriangles", "shadows", "cellSize", "joinAbove", "joinTriangles");
            Offer("Sound", Common.Sounds.Breaks, "volume", "fullAt", "silentBelow", "pitchSpread", "voices", "gap", "range");
            Offer("Limits", Common.Limits, "maxBodies", "maxSettled", "rubbleMass", "adaptBodies", "physicsShare", "frameRateToKeep", "freezeBehind", "removeBehind");
            Does("Bring it down", () => tower.Collapse(1f, Seconds, CollapseOrder.BottomUp, 1));
            Does("From the top", () => tower.Collapse(1f, Seconds * 1.4f, CollapseOrder.TopDown, 1));
            Does("Take its foot away", () => TakeOut(tower, new Vector3(0f, 1.6f, -2.4f), new Vector3(14f, 1.2f, 6.4f)));
        }
    }
}
