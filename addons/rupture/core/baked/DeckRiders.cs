// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// What only lies on a beam or a deck of a baked building: a road, a kerb, a parapet. It weighs on it, holds nothing up,
    /// and goes where it goes.
    /// </summary>
    sealed class DeckRiders
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly StrainParts strainParts;

        /// <summary>Per element: the deck it lies on, or -1.</summary>
        internal int[] deckOf;

        /// <summary>Initializes a new instance of the <see cref="DeckRiders"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal DeckRiders(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            strainParts = building.strainParts;
        }

        /// <summary>Whether an element is a deck or lies on it.</summary>
        internal bool GoesWith(int element, int deck) => element == deck || deckOf[element] == deck;

        /// <summary>Finds what rides on what.</summary>
        internal void Find()
        {
            deckOf = new int[structure.elements.Length];
            for (int m = 0; m < deckOf.Length; m++) deckOf[m] = DeckUnder(m);
            // One that also touches something that does not ride with it holds on to that: neither it nor those that hold on to it ride.
            for (bool changed = true; changed;)
            {
                changed = false;
                for (int m = 0; m < deckOf.Length; m++)
                {
                    if (deckOf[m] < 0 || OnlyRides(m)) continue;
                    deckOf[m] = -1;
                    changed = true;
                }
            }
        }

        // What an element lies on, when that bends, is heavier, and is the only such thing it lies on, and it is longer than it is tall; else -1.
        // (A wall panel between two columns rides on nothing, nor does a floor on two beams.)
        int DeckUnder(int m)
        {
            var s = structure;
            var box = s.elements[m].bounds;
            if (box.size.y >= Mathf.Max(box.size.x, box.size.z)) return -1;
            int on = -1;
            foreach (int o in Touching(m))
            {
                bool carries = pieces.CanBend(o) && s.elements[o].mass > s.elements[m].mass && box.min.y >= s.elements[o].bounds.center.y;
                if (carries) on = on == -1 || on == o ? o : -2;
            }

            return Mathf.Max(-1, on);
        }

        bool OnlyRides(int m)
        {
            int on = deckOf[m];
            if (deckOf[on] >= 0) return false;
            foreach (int o in Touching(m)) if (!GoesWith(o, on)) return false;
            return true;
        }

        IEnumerable<int> Touching(int m)
        {
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++)
            {
                if (pieces.grounded[g]) yield return m;      // (the ground: as good as another element)
                for (int i = links.start[g]; i < links.start[g + 1]; i++) if (pieces.elementOf[links.other[i]] != m) yield return pieces.elementOf[links.other[i]];
            }
        }

        /// <summary>Its weight counts with the span it lies on, piece by piece once either is broken.</summary>
        internal void PutOn(BendSolver to, bool asBaked)
        {
            // (First by the pieces that lie on it themselves, then by those.)
            for (int m = 0; m < deckOf.Length; m++) if (deckOf[m] >= 0) PutRiderOn(to, m, deckOf[m], asBaked);
            for (int m = 0; m < deckOf.Length; m++) if (deckOf[m] >= 0) PutRiderOn(to, m, -1, asBaked);
        }

        void PutRiderOn(BendSolver to, int rider, int on, bool asBaked)
        {
            var (first, end) = structure.PiecesOf(rider);
            for (int g = first; g < end; g++)
            {
                int part = strainParts.partOf[g];
                if (part >= 0 && to.spanOf[part] < 0) to.spanOf[part] = SpanBeside(to, g, on, asBaked);
            }
        }

        // The span of what a piece is joined to: of this element, or of any (-1). None: -1.
        int SpanBeside(BendSolver to, int g, int element, bool asBaked)
        {
            for (int i = links.start[g]; i < links.start[g + 1]; i++)
            {
                int o = links.other[i];
                if (strainParts.partOf[o] < 0 || (element >= 0 && pieces.elementOf[o] != element) || (!asBaked && links.broken[links.id[i]])) continue;
                if (to.spanOf[strainParts.partOf[o]] >= 0) return to.spanOf[strainParts.partOf[o]];
            }
            return -1;
        }
    }
}
