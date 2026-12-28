// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        static List<Vector3> Simplify(List<Vector3> loop)
        {
            // Drop collinear points so the ear clipper sees clean corners.
            var outp = new List<Vector3>(loop);
            bool changed = true;
            while (changed && outp.Count > 3)
            {
                changed = false;
                for (int i = 0; i < outp.Count && outp.Count > 3; i++)
                {
                    Vector3 p = outp[(i + outp.Count - 1) % outp.Count], q = outp[i], r = outp[(i + 1) % outp.Count];
                    if (Vector3.Cross(q - p, r - q).magnitude < 1e-6f * Mathf.Max(1e-3f, (r - p).magnitude))
                    {
                        outp.RemoveAt(i);
                        changed = true;
                    }
                }
            }
            return outp;
        }

        static List<Vector2> Project(List<Vector3> loop, Vector3 n, out Vector3 u, out Vector3 v)
        {
            (u, v) = Geometry.Sideways(n);
            var r = new List<Vector2>(loop.Count);
            foreach (var p in loop) r.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)));
            return r;
        }

        static float SignedArea(List<Vector2> p)
        {
            double a = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var q = p[i]; var r = p[(i + 1) % p.Count];
                a += (double)q.x * r.y - (double)r.x * q.y;
            }
            return (float)(a * 0.5);
        }

        static bool LiesIn(Vector2 pt, List<Vector2> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if ((poly[i].y > pt.y) != (poly[j].y > pt.y) &&
                    pt.x < (poly[j].x - poly[i].x) * (pt.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Triangulate the cut loops (outer loops with their holes) back into 3D triangles.</summary>
        static List<Vector3> Cap(List<List<Vector3>> loops, Vector3 n) => Cap(loops, n, out _, out _, out _);

        // (outlines: how many separate outer outlines there were, holes not counted. enclosed: the area inside them. bare: how much of
        // that was left without triangles.)
        static List<Vector3> Cap(List<List<Vector3>> loops, Vector3 n, out int outlines, out float enclosed, out float bare)
        {
            var flat = new List<List<Vector2>>();
            Vector3 u = default, v = default;
            foreach (var loop in loops) flat.Add(Project(loop, n, out u, out v));
            float offset = Vector3.Dot(loops[0][0], n), covered = 0f;
            var area = flat.ConvertAll(loop => Mathf.Abs(SignedArea(loop)));
            var (depth, parent) = Nest(flat, area);
            var result = new List<Vector3>();
            outlines = 0;
            enclosed = 0f;
            for (int i = 0; i < flat.Count; i++)
            {
                bool isHole = depth[i] % 2 == 1;
                enclosed += isHole ? -area[i] : area[i];
                if (isHole) continue;
                outlines++;
                var ears = EarClip(Bridge(Turned(flat[i], 1f), HolesIn(i, flat, depth, parent)));
                for (int k = 0; k < ears.Count; k += 3) covered += Mathf.Abs(Cross2(ears[k + 1] - ears[k], ears[k + 2] - ears[k])) * 0.5f;
                foreach (var t in ears) result.Add(t.x * u + t.y * v + offset * n);
            }

            bare = Mathf.Abs(enclosed - covered);
            return result;
        }

        static List<List<Vector2>> HolesIn(int outline, List<List<Vector2>> loops, int[] depth, int[] parent)
        {
            var holes = new List<List<Vector2>>();
            for (int j = 0; j < loops.Count; j++) if (parent[j] == outline && depth[j] % 2 == 1) holes.Add(Turned(loops[j], -1f));
            return holes;
        }

        // How many of the others each loop lies in, and the smallest of those (-1: none).
        static (int[] depth, int[] parent) Nest(List<List<Vector2>> loops, List<float> area)
        {
            var depth = new int[loops.Count];
            var parent = new int[loops.Count];
            for (int i = 0; i < loops.Count; i++)
            {
                parent[i] = -1;
                Vector2 probe = (loops[i][0] + loops[i][1]) * 0.5f;
                for (int j = 0; j < loops.Count; j++)
                {
                    if (i == j || area[j] <= area[i] || !LiesIn(probe, loops[j])) continue;
                    depth[i]++;
                    if (parent[i] < 0 || area[j] < area[parent[i]]) parent[i] = j;
                }
            }

            return (depth, parent);
        }

        // A copy that runs one way round: counter-clockwise for 1, clockwise for -1.
        static List<Vector2> Turned(List<Vector2> loop, float way)
        {
            var copy = new List<Vector2>(loop);
            if (SignedArea(copy) * way < 0f) copy.Reverse();
            return copy;
        }

        /// <summary>Join each hole to the outer loop with a two-way cut so one polygon remains.</summary>
        static List<Vector2> Bridge(List<Vector2> outer, List<List<Vector2>> holes)
        {
            var poly = outer;
            holes.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));
            foreach (var hole in holes)
            {
                int from = Rightmost(hole), to = NearestInSight(hole[from], poly, holes);
                var merged = new List<Vector2>(poly.Count + hole.Count + 2);
                for (int k = 0; k <= to; k++) merged.Add(poly[k]);
                for (int k = 0; k <= hole.Count; k++) merged.Add(hole[(from + k) % hole.Count]);
                for (int k = to; k < poly.Count; k++) merged.Add(poly[k]);
                poly = merged;
            }
            return poly;
        }

        static int Rightmost(List<Vector2> loop)
        {
            int found = 0;
            for (int k = 1; k < loop.Count; k++) if (loop[k].x > loop[found].x) found = k;
            return found;
        }

        // The corner of an outline nearest to a point with no side in between. (None: the first.)
        static int NearestInSight(Vector2 point, List<Vector2> poly, List<List<Vector2>> holes)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int k = 0; k < poly.Count; k++)
            {
                float d = (poly[k] - point).sqrMagnitude;
                if (d < bestD && Visible(point, poly[k], poly, holes)) { best = k; bestD = d; }
            }
            return best;
        }

        static float MaxX(List<Vector2> p)
        {
            float m = float.MinValue;
            foreach (var q in p) m = Mathf.Max(m, q.x);
            return m;
        }

        static bool Visible(Vector2 a, Vector2 b, List<Vector2> poly, List<List<Vector2>> holes)
        {
            bool Crosses(List<Vector2> l)
            {
                for (int i = 0; i < l.Count; i++)
                {
                    Vector2 c = l[i], d = l[(i + 1) % l.Count];
                    if (c == a || c == b || d == a || d == b) continue;
                    if (SegmentsCross(a, b, c, d)) return true;
                }
                return false;
            }
            if (Crosses(poly)) return false;
            foreach (var h in holes) if (Crosses(h)) return false;
            return true;
        }

        static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool SegmentsCross(Vector2 p, Vector2 p2, Vector2 q, Vector2 q2)
        {
            Vector2 r = p2 - p, s = q2 - q;
            float den = Cross2(r, s);
            if (Mathf.Abs(den) < 1e-12f) return false;
            float t = Cross2(q - p, s) / den, w = Cross2(q - p, r) / den;
            return t > 1e-6f && t < 1 - 1e-6f && w > 1e-6f && w < 1 - 1e-6f;
        }

        const float Flat = 1e-10f;   // a corner that turns less than this is none

        // Cuts a polygon into triangles, one corner after another.
        static List<Vector2> EarClip(List<Vector2> polygon)
        {
            var triangles = new List<Vector2>();
            var left = new List<Vector2>(polygon);
            for (int guard = 0; left.Count > 3 && guard < 10000; guard++)
            {
                int ear = 0;
                while (ear < left.Count && !IsEar(left, ear)) ear++;
                if (ear < left.Count) AddCorner(triangles, left, ear);
                // Degenerate leftovers: drop the flattest corner and go on.
                left.RemoveAt(ear < left.Count ? ear : Flattest(left));
            }

            if (left.Count == 3 && Turn(left, 1) > Flat) AddCorner(triangles, left, 1);
            return triangles;
        }

        static (Vector2 before, Vector2 at, Vector2 after) Corner(List<Vector2> loop, int i) =>
            (loop[(i + loop.Count - 1) % loop.Count], loop[i], loop[(i + 1) % loop.Count]);

        static void AddCorner(List<Vector2> triangles, List<Vector2> loop, int i)
        {
            var (a, b, c) = Corner(loop, i);
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }

        // How far the loop turns at a corner: to the left above 0.
        static float Turn(List<Vector2> loop, int i)
        {
            var (a, b, c) = Corner(loop, i);
            return Cross2(b - a, c - b);
        }

        // Whether a corner can be cut off: it sticks out, and nothing else of the loop lies in it.
        static bool IsEar(List<Vector2> loop, int i)
        {
            if (Turn(loop, i) <= Flat) return false;
            var (a, b, c) = Corner(loop, i);
            foreach (var p in loop)
                if (p != a && p != b && p != c && InTriangle(p, a, b, c)) return false;   // (where a hole is joined on, points are there twice)
            return true;
        }

        static int Flattest(List<Vector2> loop)
        {
            int flattest = 0;
            for (int i = 1; i < loop.Count; i++) if (Mathf.Abs(Turn(loop, i)) < Mathf.Abs(Turn(loop, flattest))) flattest = i;
            return flattest;
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross2(b - a, p - a), d2 = Cross2(c - b, p - b), d3 = Cross2(a - c, p - c);
            return d1 >= 0 && d2 >= 0 && d3 >= 0;
        }
    }
}
