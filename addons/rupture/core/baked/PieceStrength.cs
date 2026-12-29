// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>How much of its strength each piece of a baked building still has, after what heat and fields have taken of it.</summary>
    sealed class PieceStrength
    {
        const float Soft = 0.6f;        // of its strength: what stands on the ground with less than that left can give way as well

        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceHeat heat;

        /// <summary>What fields have taken, per piece.</summary>
        internal readonly Weakening byFields;

        /// <summary>Initializes a new instance of the <see cref="PieceStrength"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceStrength(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
            heat = building.heat;
            byFields = new Weakening(structure.pieceCount);
        }

        /// <summary>The share of its strength that a piece still has.</summary>
        internal float Of(int g)
        {
            g = pieces.WholeOf(g);      // (a smaller piece is as weak as the one it is of was)
            return byFields.IsNone ? heat.Weakened(g) : Mathf.Max(PieceHeat.LeastStrength, heat.Weakened(g) * byFields.Left(g));
        }

        /// <summary>
        /// What stands on the ground stays there whatever comes down on it, but not once it is soft: a hot column is no stump.
        /// (What was marked as foundation is.)
        /// </summary>
        internal bool Softened(int g) => Of(g) < Soft && !structure.elements[pieces.elementOf[g]].anchor;

        /// <summary>The share that the weakest piece of a floor or a beam still has, as far as it stands.</summary>
        internal float WeakestOf(int m)
        {
            if (byFields.IsNone) return heat.WeakestOf(m);
            float least = 1f;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing) least = Mathf.Min(least, Of(g));
            return least;
        }

        /// <summary>The share of its strength that fields have left a loose part, over all its pieces.</summary>
        internal float OfPart(BakedBody body)
        {
            if (byFields.IsNone) return 1f;
            float sum = 0f, mass = 0f;
            void Add(int g)
            {
                sum += byFields.Left(pieces.WholeOf(g)) * pieces.mass[g];
                mass += pieces.mass[g];
            }

            foreach (int m in body.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) Add(g);
            }

            foreach (int g in body.pieces) Add(g);
            return mass > 0f ? Mathf.Max(PieceHeat.LeastStrength, sum / mass) : 1f;
        }
    }
}
