// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>What holds what in a baked building: the joints between its pieces, and what hangs together over those that hold.</summary>
    sealed class BuildingLinks
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        /// <summary>The two pieces each joint holds together.</summary>
        internal int[] a, b;
        /// <summary>
        /// The joints of each piece, one after the other: those of piece g are start[g] up to start[g + 1]. For each of them the
        /// piece at its far end, and which joint it is.
        /// </summary>
        internal int[] start, other, id;
        /// <summary>Whether a joint has given way.</summary>
        internal bool[] broken;
        /// <summary>How large a joint is, m2, and the weight it carries before it crushes, N.</summary>
        internal float[] area, crush;
        /// <summary>Where a joint is, in the building's own space.</summary>
        internal Vector3[] point;
        readonly Queue<int> queue = new();
        /// <summary>Per piece: the mark of the last walk that came by (see NewMark).</summary>
        internal int[] mark;
        int markStamp;

        /// <summary>Initializes a new instance of the <see cref="BuildingLinks"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingLinks(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Every joint holds, as baked.</summary>
        internal void Build()
        {
            var s = structure;
            var firsts = new List<int>();
            var seconds = new List<int>();
            var areas = new List<float>();
            var points = new List<Vector3>();
            var crushes = new List<float>();
            for (int m = 0; m < s.elements.Length; m++)
            {
                var mod = s.elements[m];
                var shape = s.shapes[mod.shape];
                int first = mod.firstPiece;
                float compressive = CarriesNothing(m) ? 0f : pieces.matter[shape.physical].compressive;
                float scale = Mathf.Pow(Mathf.Abs(mod.toStructure.determinant), 2f / 3f);
                foreach (var l in shape.links)
                {
                    firsts.Add(first + l.a); seconds.Add(first + l.b); areas.Add(l.area * scale);
                    points.Add(mod.toStructure.MultiplyPoint3x4(l.point)); crushes.Add(l.area * scale * compressive);
                }
            }
            foreach (var l in s.links)
            {
                if (l.b < 0) continue;   // (it stands on the ground)
                float ca = pieces.MatterOf(pieces.elementOf[l.a]).compressive;
                float cb = pieces.MatterOf(pieces.elementOf[l.b]).compressive;
                firsts.Add(l.a); seconds.Add(l.b); areas.Add(l.area); points.Add(l.point); crushes.Add(CarriesNothing(pieces.elementOf[l.a]) || CarriesNothing(pieces.elementOf[l.b]) ? 0f : l.area * Mathf.Min(ca, cb));
            }
            a = firsts.ToArray(); b = seconds.ToArray(); area = areas.ToArray(); point = points.ToArray(); crush = crushes.ToArray();
            broken = new bool[a.Length];
            int n = pieces.state.Length;     // (the smaller ones hold on to nothing)
            start = new int[n + 1];
            for (int i = 0; i < a.Length; i++) { start[a[i] + 1]++; start[b[i] + 1]++; }
            for (int i = 0; i < n; i++) start[i + 1] += start[i];
            other = new int[a.Length * 2]; id = new int[a.Length * 2];
            var at = new int[n];
            for (int i = 0; i < a.Length; i++)
            {
                int ia = start[a[i]] + at[a[i]]++, ib = start[b[i]] + at[b[i]]++;
                other[ia] = b[i]; id[ia] = i;
                other[ib] = a[i]; id[ib] = i;
            }
        }

        bool CarriesNothing(int element) => structure.glassCarriesNothing && pieces.Shatters(element);

        /// <summary>Whether a joint still holds two standing pieces together.</summary>
        internal bool Joins(int link) => !broken[link] && pieces.state[a[link]] == Standing && pieces.state[b[link]] == Standing;

        /// <summary>A mark that no piece carries yet.</summary>
        internal int NewMark()
        {
            mark ??= new int[pieces.state.Length];
            return ++markStamp;
        }

        /// <summary>Marks every standing piece that is joined to the ground, and returns the mark.</summary>
        internal int MarkHeld()
        {
            int held = NewMark();
            for (int g = 0; g < mark.Length; g++)
                if (pieces.state[g] == Standing && pieces.grounded[g] && mark[g] != held) Follow(g, held);
            return held;
        }

        /// <summary>
        /// Marks a piece and all that hangs together with it, through joints that hold, in the body it is in (or standing, as it
        /// does). Lists them too, in the order they are reached. within: only in this element.
        /// </summary>
        internal void Follow(int from, int stamp, List<int> reached = null, int within = -1)
        {
            int whose = pieces.state[from];
            mark[from] = stamp; queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int g = queue.Dequeue();
                reached?.Add(g);
                for (int i = start[g]; i < start[g + 1]; i++)
                {
                    int o = other[i];
                    if (pieces.state[o] != whose || mark[o] == stamp || broken[id[i]] || (within >= 0 && pieces.elementOf[o] != within)) continue;
                    mark[o] = stamp;
                    queue.Enqueue(o);
                }
            }
        }
    }
}
