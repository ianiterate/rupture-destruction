// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// How cracked each piece of a baked building looks: 0 not at all, 1 as much as a piece can without breaking. It only grows, and
    /// is forgotten when the building is put back whole. It is a look and no more: a cracked piece is as strong as another.
    /// </summary>
    sealed class PieceCracks
    {
        const float Least = 0.04f;          // less than this more is not worth drawing anew
        const float FromStrain = 0.55f;     // how cracked a part looks that is about to wear
        const float Shows = 0.12f;          // of the way from what it carries in the whole building to the most it can: from there on it cracks
        const float GlassFrom = 0.2f;       // how cracked a wall is when the panes in it crack along

        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;

        /// <summary>How cracked each piece looks. Null: none ever was.</summary>
        internal float[] of;

        /// <summary>Something that lets cracks run: on which piece, how wide they begin there, and where that is, in the building's own space.</summary>
        internal struct Cause
        {
            public int piece;
            public float share;
            public Vector3 at;
            public bool struck;     // something struck it just there
            public bool round;      // from all round the piece, which is gone
        }

        // What is still to be drawn, by element, those that wait longest first.
        readonly Queue<int> changed = new();
        readonly Dictionary<int, List<Cause>> causes = new();
        readonly Stack<List<Cause>> spare = new();

        /// <summary>Initializes a new instance of the <see cref="PieceCracks"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceCracks(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
        }

        /// <summary>How the material of an element cracks. Null: it does not.</summary>
        internal CrackStyle StyleOf(int element) => CrackStyle.Of(pieces.MatterOf(element).behaviour);

        /// <summary>How many elements there is something new to draw of.</summary>
        internal int News => changed.Count;

        /// <summary>A piece looks at least this cracked from now on.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="share">How much, 0 to 1.</param>
        internal void Open(int piece, float share) => Open(piece, share, pieces.centre[piece], false);

        /// <summary>A piece looks at least this cracked from now on, and the cracks run from a point.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="share">How much, 0 to 1.</param>
        /// <param name="at">The point, in the building's own space.</param>
        internal void Open(int piece, float share, Vector3 at) => Open(piece, share, at, true);

        void Open(int piece, float share, Vector3 at, bool struck)
        {
            float had = of == null ? 0f : of[piece];
            if (share >= had + Least || (share >= 1f && had < 1f)) Add(new Cause { piece = piece, share = share, at = at, struck = struck });
        }

        void Add(Cause cause)
        {
            int m = pieces.elementOf[cause.piece];
            if (!building.showCracks || StyleOf(m) == null) return;
            cause.share = Mathf.Min(cause.share, 1f);
            of ??= new float[structure.pieceCount];
            of[cause.piece] = Mathf.Max(of[cause.piece], cause.share);
            if (!causes.TryGetValue(m, out var list))
            {
                causes[m] = list = spare.Count > 0 ? spare.Pop() : new List<Cause>();
                changed.Enqueue(m);
            }

            list.Add(cause);
        }

        /// <summary>The next element to draw anew, and why; -1 if there is none. (To be given back, with <see cref="Done"/> or <see cref="Later"/>.)</summary>
        internal int Next(out List<Cause> why)
        {
            why = null;
            if (changed.Count == 0) return -1;
            int m = changed.Dequeue();
            why = causes[m];
            return m;
        }

        /// <summary>An element is drawn, or never will be.</summary>
        internal void Done(int m)
        {
            causes.Remove(m, out var list);
            list.Clear();
            spare.Push(list);
        }

        /// <summary>An element cannot be drawn yet: it comes back later.</summary>
        internal void Later(int m) => changed.Enqueue(m);

        /// <summary>A bullet marked a piece and did not break it. Each one adds to the last.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="calibre">How thick the bullet is, m.</param>
        /// <param name="at">Where it hit, in the building's own space.</param>
        internal void Shot(int piece, float calibre, Vector3 at)
        {
            var style = StyleOf(pieces.elementOf[piece]);
            if (style != null) Add(new Cause { piece = piece, share = (of == null ? 0f : of[piece]) + style.Shot(calibre), at = at, struck = true });
        }

        /// <summary>A blow landed that did not break a piece.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="energy">The energy of the blow, J.</param>
        /// <param name="at">Where it landed, in the building's own space.</param>
        internal void Knocked(int piece, float energy, Vector3 at)
        {
            var matter = pieces.MatterOf(pieces.elementOf[piece]);
            float breaks = pieces.mass[piece] / Mathf.Max(1f, matter.density) * matter.shatterEnergy;
            Open(piece, 0.6f * Mathf.Sqrt(Mathf.Clamp01(energy / Mathf.Max(1f, breaks))), at);
        }

        /// <summary>A piece was struck out of what stands: what is left round the hole is cracked.</summary>
        /// <param name="piece">The piece that is gone.</param>
        internal void Lost(int piece)
        {
            var style = building.showCracks ? StyleOf(pieces.elementOf[piece]) : null;
            if (style != null) Add(new Cause { piece = piece, share = style.besideHole, at = pieces.centre[piece], struck = true, round = true });
        }

        /// <summary>A part carries more than it did in the whole building.</summary>
        /// <param name="source">The part: an element, or a piece of a floor or of a broken one (see <see cref="BuildingPieces.FirstOf"/>).</param>
        /// <param name="strain">What it carries, as a share of the most it can.</param>
        /// <param name="whole">The same in the whole building.</param>
        internal void Strained(int source, float strain, float whole)
        {
            float from = Mathf.Lerp(whole, 1f, Shows);
            if (strain > from) Give(source, FromStrain * Mathf.Sqrt(Mathf.InverseLerp(from, 1f, strain)));
        }

        /// <summary>A part that carries too much wears.</summary>
        /// <param name="source">The part.</param>
        /// <param name="wear">How far, 0 to 1: at 1 it gives way.</param>
        internal void Worn(int source, float wear) => Give(source, Mathf.Lerp(FromStrain, 1f, wear));

        /// <summary>A beam or a floor is bent more than it was in the whole building: it cracks where it is bent hardest.</summary>
        /// <param name="element">The beam or floor.</param>
        /// <param name="at">Where that is, in the building's own space.</param>
        /// <param name="strain">How much it is bent, as a share of the most it can be.</param>
        /// <param name="whole">The same in the whole building.</param>
        internal void Bent(int element, Vector3 at, float strain, float whole)
        {
            float from = Mathf.Lerp(whole, 1f, Shows);
            if (strain > from) OpenNear(element, at, FromStrain * Mathf.Sqrt(Mathf.InverseLerp(from, 1f, strain)));
        }

        /// <summary>A beam or a floor that is bent too far wears.</summary>
        /// <param name="element">The beam or floor.</param>
        /// <param name="at">Where it is bent hardest, in the building's own space.</param>
        /// <param name="wear">How far, 0 to 1: at 1 it snaps.</param>
        internal void WornBent(int element, Vector3 at, float wear) => OpenNear(element, at, Mathf.Lerp(FromStrain, 1f, wear));

        void OpenNear(int element, Vector3 at, float share)
        {
            if (!building.showCracks || StyleOf(element) == null) return;
            var (first, end) = structure.PiecesOf(element);
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int g = first; g < end; g++)
            {
                float far = (pieces.centre[g] - at).sqrMagnitude;
                if (pieces.state[g] != Standing || far >= best) continue;
                best = far;
                nearest = g;
            }

            if (nearest >= 0) Open(nearest, share, at, false);
        }

        // (Two places in a whole element, the same in every run.)
        void Give(int source, float share)
        {
            if (!building.showCracks) return;
            int first = pieces.FirstOf(source), count = pieces.CountOf(source);
            Open(first + Spot(source, 0, count), share);
            if (count > 6) Open(first + Spot(source, 1, count), share * 0.8f);
            if (share >= GlassFrom) CrackPanes(first, first + count, share);
        }

        static int Spot(int source, uint which, int count) => Mathf.Min(count - 1, (int)(CrackSpread.Any((uint)source, 77 + which) * count));

        // Glass gives least of all: the panes in a wall that is pressed together crack before the wall does.
        void CrackPanes(int first, int end, float share)
        {
            for (int g = first; g < end; g++)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                {
                    int o = links.other[i];
                    if (pieces.state[o] == Standing && !links.broken[links.id[i]] && pieces.Shatters(pieces.elementOf[o]) && !pieces.Shatters(pieces.elementOf[g])) Open(o, share);
                }
        }

        /// <summary>None is cracked: the building is put back whole.</summary>
        internal void Forget()
        {
            of = null;
            changed.Clear();
            causes.Clear();
        }
    }
}
