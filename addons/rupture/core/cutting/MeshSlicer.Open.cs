// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        // The edges of the outer surface that only one triangle uses, each as that triangle runs it.
        static List<(Vector3, Vector3)> OpenEdges(Part part)
        {
            var count = new Dictionary<(Vector3Int, Vector3Int), (Vector3, Vector3)>(part.Outside.Count + part.Inside.Count + 16);
            var again = new List<(Vector3, Vector3)>();   // (where two walls meet in an edge, two triangles run it the same way)
            // Both lists: a mesh's second material is kept in the second, and its border is no hole.
            foreach (var t in part.tris)
                for (int i = 0; i + 2 < t.Count; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3 a = t[i + e], b = t[i + (e + 1) % 3];
                        var back = (Key(b), Key(a));
                        if (!count.Remove(back) && !count.TryAdd((Key(a), Key(b)), (a, b))) again.Add((a, b));
                    }
            again.AddRange(count.Values);
            return again;
        }

        /// <summary>Whether the mesh has holes: edges of its surface that only one triangle uses (a Plane, a cup, a mesh with a missing face).</summary>
        /// <param name="part">The part to look at.</param>
        /// <returns>True when it is not closed.</returns>
        public static bool IsOpen(Part part)
        {
            // The same count as OpenEdges, on corner numbers instead of points: a tenth of the memory, and
            // this is asked of every mesh that is sliced.
            int n = part.Outside.Count + part.Inside.Count;
            var corner = new Dictionary<Vector3Int, int>(n / 3 + 16);
            var oneWay = new HashSet<long>();
            foreach (var t in part.tris)
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    int a = Corner(corner, t[i]), b = Corner(corner, t[i + 1]), c = Corner(corner, t[i + 2]);
                    Edge(oneWay, a, b); Edge(oneWay, b, c); Edge(oneWay, c, a);
                }
            return oneWay.Count > 0;
        }

        static int Corner(Dictionary<Vector3Int, int> corners, Vector3 p)
        {
            var k = Key(p);
            if (!corners.TryGetValue(k, out int i)) corners[k] = i = corners.Count;
            return i;
        }

        // An edge met the other way round closes it; otherwise it waits for its other side.
        static void Edge(HashSet<long> oneWay, int a, int b)
        {
            if (!oneWay.Remove(((long)b << 32) | (uint)a)) oneWay.Add(((long)a << 32) | (uint)b);
        }

        /// <summary>
        /// A closed copy of an open mesh, so it can be broken. Each hole is filled with a flat or fanned cap;
        /// a mesh that encloses next to nothing that way (a Plane, a sheet) is given <paramref name="thickness"/>
        /// instead, its surface pushed half each way.
        /// </summary>
        /// <param name="part">The open part.</param>
        /// <param name="thickness">How thick a sheet is made, m.</param>
        /// <param name="shell">Always give an open mesh thickness, a shell of its surface, never fill its holes.</param>
        /// <returns>The part, closed; the part itself when it has no holes.</returns>
        public static Part Closed(Part part, float thickness, bool shell = false)
        {
            var open = Rims(part);
            var holes = Holes(open);
            if (holes.Count == 0) return part;
            if (shell) return Thicken(part, open, thickness);
            var capped = new Part();
            capped.Add(part);
            foreach (var loop in holes) capped.Outside.AddRange(FillHole(loop));
            return Mathf.Abs(Volume(capped)) > Area(part) * thickness * 0.5f ? capped : Thicken(part, open, thickness);
        }

        // The holes' rims, each running the way its cap must: against the triangles beside it.
        static List<List<Vector3>> HoleLoops(List<(Vector3, Vector3)> open)
        {
            var next = new Dictionary<Vector3Int, Vector3>();
            var at = new Dictionary<Vector3Int, Vector3>();
            foreach (var (a, b) in open) { next[Key(b)] = a; at[Key(b)] = b; }
            var loops = new List<List<Vector3>>();
            var used = new HashSet<Vector3Int>();
            foreach (var start in at.Keys)
            {
                if (used.Contains(start)) continue;
                var loop = new List<Vector3>();
                var k = start;
                while (used.Add(k) && next.TryGetValue(k, out var p))
                {
                    loop.Add(at[k]);
                    k = Key(p);
                }
                if (loop.Count >= 3) loops.Add(loop);
            }
            return loops;
        }

        static List<Vector3> FillHole(List<Vector3> loop)
        {
            Vector3 n = Vector3.zero, c = Vector3.zero;
            for (int i = 0; i < loop.Count; i++)
            {
                Vector3 a = loop[i], b = loop[(i + 1) % loop.Count];
                n += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y));
                c += a;
            }
            c /= loop.Count;
            if (n.sqrMagnitude < 1e-16f) return new List<Vector3>();
            n.Normalize();
            float flat = 0f, size = 0f;
            foreach (var p in loop) { flat = Mathf.Max(flat, Mathf.Abs(Vector3.Dot(p - c, n))); size = Mathf.Max(size, (p - c).magnitude); }
            var tris = flat < size * 0.02f ? FlatLid(loop, c, n) : new List<Vector3>();
            if (tris.Count > 0) return tris;
            for (int i = 0; i < loop.Count; i++) tris.AddRange(new[] { c, loop[i], loop[(i + 1) % loop.Count] });
            return tris;
        }

        // A cap put on the rim exactly, facing the way the rim runs. (Empty: the rim crosses itself.)
        static List<Vector3> FlatLid(List<Vector3> loop, Vector3 c, Vector3 n)
        {
            List<Vector3> tris;
            try { tris = Cap(new List<List<Vector3>> { loop }, n); }
            catch (System.ArgumentException) { return new List<Vector3>(); }
            for (int i = 0; i < tris.Count; i++) tris[i] -= n * Vector3.Dot(tris[i] - c, n);
            Vector3 facing = Vector3.zero;
            for (int i = 0; i + 2 < tris.Count; i += 3) facing += Vector3.Cross(tris[i + 1] - tris[i], tris[i + 2] - tris[i]);
            if (Vector3.Dot(facing, n) >= 0f) return tris;
            for (int i = 0; i + 2 < tris.Count; i += 3)
                (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
            return tris;
        }

        // A sheet made solid: its surface pushed half the thickness each way along its normals, and walls round its rim.
        static Part Thicken(Part part, List<(Vector3, Vector3)> open, float thickness)
        {
            var normal = new Dictionary<Vector3Int, Vector3>();
            foreach (var t in part.tris)
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                    for (int c = 0; c < 3; c++) normal[Key(t[i + c])] = normal.TryGetValue(Key(t[i + c]), out var s) ? s + n : n;
                }
            float h = thickness * 0.5f;
            Vector3 Up(Vector3 p) => p + normal[Key(p)].normalized * h;
            Vector3 Down(Vector3 p) => p - normal[Key(p)].normalized * h;
            var solid = new Part();
            for (int list = 0; list < 2; list++)
            {
                var t = part.tris[list];
                var to = solid.tris[list];
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    to.Add(Up(t[i])); to.Add(Up(t[i + 1])); to.Add(Up(t[i + 2]));
                    to.Add(Down(t[i])); to.Add(Down(t[i + 2])); to.Add(Down(t[i + 1]));
                }
            }
            var o = solid.Outside;
            foreach (var (a, b) in open) o.AddRange(new[] { Up(b), Up(a), Down(a), Up(b), Down(a), Down(b) });
            return solid;
        }
    }
}
