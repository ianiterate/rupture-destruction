// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        /// <summary>
        /// The separate islands of a part: the groups of its triangles that share corners, each a closed solid
        /// of its own (a chair's legs modelled apart from its seat, the panes of a window).
        /// </summary>
        /// <param name="part">The part to split.</param>
        /// <returns>Each island as a part; the part itself when it is one island.</returns>
        public static List<Part> Islands(Part part)
        {
            // A part cut from one island along one outline is one island: nothing to look for (see Slice).
            if (part.oneIsland) return new List<Part> { part };
            var islands = Separate(part);
            foreach (var island in islands) island.oneIsland = true;
            return islands;
        }

        // The islands worked out from the triangles, whatever is known of the part.
        internal static List<Part> Separate(Part part)
        {
            int room = (part.Outside.Count + part.Inside.Count) / 3 + 16;
            var corners = new Dictionary<Vector3Int, int>(room);
            var joined = new Joined(0, room);
            var first = new[] { JoinCorners(part.Outside, corners, joined), JoinCorners(part.Inside, corners, joined) };
            // One island, as most parts are: the part itself, and nothing is copied.
            if (AllInOne(first, joined)) return new List<Part> { part };
            var islands = new Dictionary<int, Part>();
            for (int s = 0; s < 2; s++)
            {
                var t = part.tris[s];
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    int group = joined.GroupOf(first[s][i / 3]);
                    if (!islands.TryGetValue(group, out var island)) islands[group] = island = new Part();
                    Add3(island.tris[s], t[i], t[i + 1], t[i + 2]);
                }
            }
            return new List<Part>(islands.Values);
        }

        // Joins the three corners of every triangle. Returns the number of each triangle's first one.
        static List<int> JoinCorners(List<Vector3> t, Dictionary<Vector3Int, int> numbers, Joined joined)
        {
            var first = new List<int>(t.Count / 3);
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                int a = NumberOf(t[i]), b = NumberOf(t[i + 1]), c = NumberOf(t[i + 2]);
                joined.Join(b, a);
                joined.Join(c, a);
                first.Add(a);
            }
            return first;

            int NumberOf(Vector3 corner)
            {
                var place = Vector3Int.RoundToInt(corner * 1e4f);
                if (!numbers.TryGetValue(place, out int number)) numbers[place] = number = joined.Add();
                return number;
            }
        }

        static bool AllInOne(List<int>[] corners, Joined joined)
        {
            int only = -1;
            foreach (var some in corners)
                foreach (int corner in some)
                {
                    int group = joined.GroupOf(corner);
                    if (only < 0) only = group;
                    else if (group != only) return false;
                }
            return true;
        }
    }
}
