// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Baked
{
    /// <summary>What the parts of a baked building carry, as shares of the most each can.</summary>
    sealed class PartStrains
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;

        /// <summary>What each was made to carry, kg: what it carries in the whole building, or its fair share if that is more.</summary>
        internal float[] elementHolds, pieceHolds;
        /// <summary>How much it carries now, as a share of the most it can.</summary>
        internal float[] elementStrain, pieceStrain;
        /// <summary>And in the whole building.</summary>
        internal float[] elementStrainWhole, pieceStrainWhole;
        /// <summary>What the parts of the building as baked were, by their source.</summary>
        internal int[] wholeFrom;
        /// <summary>And what each of them carries, kg.</summary>
        internal float[] wholeCarried;
        /// <summary>How uneven they were when that was made shares of.</summary>
        internal float unevenOfWhole;
        /// <summary>How near the most loaded storey is to giving way, or with strain on the part that carries most, and how high that is in the world, m.</summary>
        internal float stress, stressHeight;
        /// <summary>
        /// The parts that carry more than they can, as last worked out: the worst first. (pushed: they would not, but for what
        /// pushes the building over.)
        /// </summary>
        internal readonly List<(int source, float strain, bool pushed)> overloaded = new();

        /// <summary>Initializes a new instance of the <see cref="PartStrains"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartStrains(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
        }

        /// <summary>Whether what each part was made to carry is known.</summary>
        internal bool IsReady => elementHolds != null;

        /// <summary>A number of its own for every part, the same in every run: 1 for all of them when none is uneven.</summary>
        internal float Strength(int piece)
        {
            uint h = (uint)piece * 2654435761u;
            h ^= h >> 15;
            // (Rounded to a float on purpose: the Editor works in doubles, and the last digit of every strain would hang on it.)
#pragma warning disable S1905 // This cast is what rounds it.
            float weakest = (float)(1f - building.uneven);
#pragma warning restore S1905
            return weakest + 2f * building.uneven * ((h & 0xFFFF) / 65535f);
        }

        /// <summary>What the parts of the whole building carry, as shares of the most each can.</summary>
        internal void ShareWhole()
        {
            unevenOfWhole = building.uneven;
            for (int i = 0; i < wholeFrom.Length; i++)
            {
                int from = wholeFrom[i];
                if (from >= 0) elementStrainWhole[from] = wholeCarried[i] / (elementHolds[from] * building.safety * Strength(structure.elements[from].firstPiece));
                else pieceStrainWhole[~from] = wholeCarried[i] / (pieceHolds[~from] * building.safety * Strength(~from));
            }
        }

        /// <summary>The building is as baked, and so is what its parts carry.</summary>
        internal void CarryWhole()
        {
            System.Array.Copy(elementStrainWhole, elementStrain, elementStrain.Length);
            System.Array.Copy(pieceStrainWhole, pieceStrain, pieceStrain.Length);
        }

        /// <summary>What an element that is one part carries in the building as baked, kg; 0 for a floor, which is as many parts as it has pieces.</summary>
        internal float WholeLoadOf(int m)
        {
            int at = IsReady ? System.Array.IndexOf(wholeFrom, m) : -1;
            return at < 0 ? 0f : wholeCarried[at];
        }
    }
}
