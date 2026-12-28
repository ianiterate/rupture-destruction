// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        /// <summary>
        /// Join pieces into larger chunks of irregular outline: each piece goes to the nearest of
        /// <paramref name="count"/> centres picked among the pieces, and the faces two joined pieces share
        /// are dropped, so each chunk is one closed solid.
        /// </summary>
        /// <param name="cells">The pieces, closed solids.</param>
        /// <param name="count">How many chunks to make.</param>
        /// <param name="seed">Picks the centres.</param>
        /// <returns>The chunks; the pieces themselves when there are no more of them than chunks asked.</returns>
        public static List<MeshSlicer.Part> Clusters(List<MeshSlicer.Part> cells, int count, int seed)
        {
            if (count < 1 || cells.Count <= count) return cells;
            var chunks = new List<MeshSlicer.Part>();
            foreach (var group in ClusterGroups(cells.ConvertAll(MeshSlicer.Centroid), count, seed)) chunks.Add(Join(group.ConvertAll(i => cells[i])));
            return chunks;
        }

        // Which pieces go together, by their middles.
        static List<List<int>> ClusterGroups(List<Vector3> middles, int count, int seed)
        {
            var centres = SpreadOut(middles, count, new System.Random(seed * 7919 + 13));
            var groups = new List<int>[count];
            for (int i = 0; i < middles.Count; i++)
            {
                ref var group = ref groups[NearestTo(middles[i], centres)];
                group ??= new List<int>();
                group.Add(i);
            }
            var made = new List<List<int>>();
            foreach (var g in groups) if (g != null) made.Add(g);
            return made;
        }

        // Some of the points, spread out: each next one the farthest from those already picked.
        static List<Vector3> SpreadOut(List<Vector3> points, int count, System.Random rng)
        {
            int n = points.Count;
            var picked = new List<Vector3> { points[rng.Next(n)] };
            var far = new float[n];
            for (int i = 0; i < n; i++) far[i] = (points[i] - picked[0]).sqrMagnitude;
            while (picked.Count < count)
            {
                int best = 0;
                for (int i = 1; i < n; i++) if (far[i] * (0.6f + 0.8f * (float)rng.NextDouble()) > far[best]) best = i;
                picked.Add(points[best]);
                for (int i = 0; i < n; i++) far[i] = Mathf.Min(far[i], (points[i] - points[best]).sqrMagnitude);
            }
            return picked;
        }

        static int NearestTo(Vector3 point, List<Vector3> centres)
        {
            int near = 0;
            for (int c = 1; c < centres.Count; c++) if ((point - centres[c]).sqrMagnitude < (point - centres[near]).sqrMagnitude) near = c;
            return near;
        }

        /// <summary>Merge closed cells into one closed part, dropping the faces they share.</summary>
        public static MeshSlicer.Part Weld(List<MeshSlicer.Part> cells)
        {
            // Count, per plane, how many kept cells have inside faces on it from each side.
            var sides = new Dictionary<(int, int, int, int), int>();
            var keys = new List<List<(int, int, int, int)>>();
            foreach (var c in cells)
            {
                var k = new List<(int, int, int, int)>();
                var t = c.Inside;
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                    float len = n.magnitude;
                    if (len < 1e-9f) { k.Add((0, 0, 0, int.MinValue)); continue; }
                    n /= len;
                    var key = PlaneKey(n, Vector3.Dot(n, t[i]));
                    k.Add(key);
                }
                foreach (var key in new HashSet<(int, int, int, int)>(k)) { sides.TryGetValue(key, out int v); sides[key] = v + 1; }
                keys.Add(k);
            }
            var welded = new MeshSlicer.Part();
            for (int ci = 0; ci < cells.Count; ci++)
            {
                welded.Outside.AddRange(cells[ci].Outside);
                var t = cells[ci].Inside;
                for (int i = 0, f = 0; i < t.Count; i += 3, f++)
                {
                    var (a, b2, c2, d) = keys[ci][f];
                    // A face whose plane is covered from the other side by another kept cell is inside.
                    if (d != int.MinValue && sides.ContainsKey((-a, -b2, -c2, -d))) continue;
                    welded.Inside.Add(t[i]); welded.Inside.Add(t[i + 1]); welded.Inside.Add(t[i + 2]);
                }
            }
            return welded;
        }

        static (int, int, int, int) PlaneKey(Vector3 n, float d) =>
            (Mathf.RoundToInt(n.x * 500f), Mathf.RoundToInt(n.y * 500f), Mathf.RoundToInt(n.z * 500f), Mathf.RoundToInt(d * 500f));

        // The pieces as one solid: an inside face is left out where another piece of the group lies just beyond it.
        static MeshSlicer.Part Join(List<MeshSlicer.Part> group)
        {
            if (group.Count == 1) return group[0];
            var bounds = group.ConvertAll(BoundsOf);
            var joined = new MeshSlicer.Part();
            for (int g = 0; g < group.Count; g++)
            {
                var p = group[g];
                joined.Outside.AddRange(p.Outside);
                var t = p.Inside;
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                    if (n.sqrMagnitude < 1e-20f) continue;
                    bool shared = false;
                    for (int o = 0; o < group.Count && !shared; o++)
                        shared = o != g && LiesAgainst(group[o], bounds[o], t[i], t[i + 1], t[i + 2], n);
                    if (!shared) joined.Inside.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
                }
            }
            return joined;
        }

        // Whether a face lies against another part: a point just outside its middle is in that. (Looked for closer by as
        // well, where the other part runs out to nothing.)
        static bool LiesAgainst(MeshSlicer.Part other, Bounds bounds, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            Vector3 middle = (a + b + c) / 3f, off = normal.normalized;
            foreach (float far in new[] { 2e-4f, 2e-5f })
                if (bounds.Contains(middle + off * far) && MeshSlicer.Contains(other, middle + off * far)) return true;
            return false;
        }
    }
}
