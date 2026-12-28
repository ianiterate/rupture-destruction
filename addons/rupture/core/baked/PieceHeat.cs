// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>How hot each piece of a baked building is, and how much of its strength that leaves it. (A building that nothing heats has none of this.)</summary>
    sealed class PieceHeat
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        /// <summary>Of what it had. (None at all will not do: the loads are shares of it.)</summary>
        internal const float LeastStrength = 0.02f;
        /// <summary>
        /// Per piece how hot it is, degrees C, and the share of its strength that leaves it. Each column and wall has one
        /// temperature, each piece of a floor or a beam its own. Null: nothing was ever heated.
        /// </summary>
        internal float[] of, strength;

        /// <summary>Initializes a new instance of the <see cref="PieceHeat"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceHeat(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>From now on every piece has a temperature.</summary>
        internal void Begin()
        {
            if (of != null) return;
            of = new float[structure.pieceCount]; strength = new float[structure.pieceCount];
            System.Array.Fill(of, HeatLimits.Cold); System.Array.Fill(strength, 1f);
        }

        /// <summary>How heat takes the strength of an element.</summary>
        internal HeatLimits LimitsOf(int m) => pieces.MatterOf(m).Heat;

        /// <summary>The share of its strength that the heat has left a piece.</summary>
        internal float Weakened(int g) => strength == null ? 1f : strength[g];

        /// <summary>And the weakest piece of a floor or a beam, as far as it stands.</summary>
        internal float WeakestOf(int m)
        {
            if (strength == null) return 1f;
            float least = 1f;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing) least = Mathf.Min(least, strength[g]);
            return least;
        }
    }
}
