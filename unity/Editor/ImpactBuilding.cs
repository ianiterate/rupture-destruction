using System;
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The building of an <see cref="ImpactPlan"/>, with its parts read for as long as its size is worked out.</summary>
    sealed class ImpactBuilding : IDisposable
    {
        readonly BreakableBuilding building;
        readonly List<GameObject> from;

        ImpactBuilding(BreakableBuilding building)
        {
            this.building = building;
            BreakableBuildingBaker.Gather(building, out var elements, out _, out from, true);
            Elements = elements;
        }

        /// <summary>Its parts.</summary>
        internal List<BakeElement> Elements { get; }

        /// <summary>What was baked from the parts as they are now, or null.</summary>
        internal BakedStructure Baked => building.baked && building.bakedFingerprint == BreakableBuildingBaker.Fingerprint(building, from) ? building.baked : null;

        /// <summary>What it is made of where nothing else is said.</summary>
        internal RuptureMaterial Material => BreakableBuildingBaker.MaterialOf(building);

        /// <summary>About how heavy its pieces are, kg.</summary>
        internal float PieceMass => building.pieceMass;

        /// <summary>The most pieces one part is cut into.</summary>
        internal int MaxPieces => building.maxPieces;

        /// <summary>How many pieces each pane of glass is cut into. 0: as many as its weight asks for.</summary>
        internal int GlassPieces => building.glassPieces;

        /// <summary>Reads a building.</summary>
        /// <param name="building">The building, or null.</param>
        /// <returns>It, or null if there is none.</returns>
        internal static ImpactBuilding Of(BreakableBuilding building) => building ? new ImpactBuilding(building) : null;

        /// <summary>What was read of it goes.</summary>
        public void Dispose() => BreakableBuildingBaker.DropCopies(Elements, from);
    }
}
