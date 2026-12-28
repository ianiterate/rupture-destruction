// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Which edges of a surface have no other side. Faces that meet need not be divided at the same corners: one
    // long edge may lie against three short ones.
    public static partial class MeshSlicer
    {
        // How far from an edge a corner may lie and still be on it (m).
        const float OnEdge = 1e-4f;

        // Points a hair apart (the same crossing worked out from two triangles that do not share an edge exactly)
        // can fall either side of a grid line: each is given the place of a neighbour already seen.
        sealed class Weld
        {
            readonly Dictionary<Vector3Int, Vector3Int> places = new();

            public Vector3Int Of(Vector3 p)
            {
                var k = Key(p);
                if (places.TryGetValue(k, out var w)) return w;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            var n = new Vector3Int(k.x + dx, k.y + dy, k.z + dz);
                            if ((dx != 0 || dy != 0 || dz != 0) && places.TryGetValue(n, out w) && w == n) { places[k] = w; return w; }
                        }
                places[k] = k;
                return k;
            }
        }

        // The edges, each as its triangle runs it, that no edge the other way round lies against. One edge against
        // several is matched part by part.
        static List<(Vector3, Vector3)> Unmatched(List<(Vector3, Vector3)> edges)
        {
            if (edges.Count == 0) return edges;
            var weld = new Weld();
            var left = Leftover(edges, weld);
            if (left.Count == 0) return left;
            var corners = new Dictionary<Vector3Int, Vector3>();
            foreach (var (a, b) in left) { corners[weld.Of(a)] = a; corners[weld.Of(b)] = b; }
            var sorted = new Sorted(corners.Values);
            var parts = new List<(Vector3, Vector3)>(left.Count * 2);
            var between = new List<(float along, Vector3 point)>();
            foreach (var (a, b) in left)
            {
                sorted.On(a, b, between);
                Vector3 from = a;
                foreach (var (_, point) in between) { parts.Add((from, point)); from = point; }
                parts.Add((from, b));
            }
            return parts.Count == left.Count ? left : Leftover(parts, weld);
        }

        // Points in order along the axis they are spread out most on, so an edge looks only at those beside it.
        sealed class Sorted
        {
            readonly List<Vector3> points;
            readonly int axis;

            public Sorted(ICollection<Vector3> from)
            {
                points = new List<Vector3>(from);
                var box = new Bounds(points[0], Vector3.zero);
                foreach (var p in points) box.Encapsulate(p);
                axis = Geometry.Longest(box.size);
                points.Sort((p, q) => p[axis].CompareTo(q[axis]));
            }

            // The points that lie on an edge between its ends, in the order it passes them.
            public void On(Vector3 a, Vector3 b, List<(float along, Vector3 point)> between)
            {
                between.Clear();
                Vector3 dir = b - a;
                float length = dir.magnitude;
                if (length < OnEdge * 2f) return;
                dir /= length;
                float from = Mathf.Min(a[axis], b[axis]) - OnEdge, to = Mathf.Max(a[axis], b[axis]) + OnEdge;
                int low = 0, high = points.Count;
                while (low < high)
                {
                    int middle = (low + high) / 2;
                    if (points[middle][axis] < from) low = middle + 1; else high = middle;
                }
                for (int i = low; i < points.Count && points[i][axis] <= to; i++)
                {
                    Vector3 p = points[i];
                    float along = Vector3.Dot(p - a, dir);
                    if (along > OnEdge && along < length - OnEdge && (p - a - dir * along).sqrMagnitude < OnEdge * OnEdge) between.Add((along, p));
                }
                between.Sort((x, y) => x.along.CompareTo(y.along));
            }
        }

        // What is left when edges between the same two corners that run against each other are taken away.
        static List<(Vector3, Vector3)> Leftover(List<(Vector3, Vector3)> edges, Weld weld)
        {
            var waiting = new Dictionary<(Vector3Int, Vector3Int), Stack<(Vector3, Vector3)>>();
            foreach (var edge in edges)
            {
                Vector3Int a = weld.Of(edge.Item1), b = weld.Of(edge.Item2);
                if (a == b) continue;
                if (waiting.TryGetValue((b, a), out var against) && against.Count > 0) { against.Pop(); continue; }
                if (!waiting.TryGetValue((a, b), out var same)) waiting[(a, b)] = same = new Stack<(Vector3, Vector3)>();
                same.Push(edge);
            }
            var left = new List<(Vector3, Vector3)>();
            foreach (var edge in waiting.Values) left.AddRange(edge);
            return left;
        }

        // The rims of the holes in a surface: its edges that no other lies against, each as its triangle runs it. (Those that are
        // only divided differently on their two sides, as a cut leaves them, are none.)
        static List<(Vector3, Vector3)> Rims(Part part) => Unmatched(OpenEdges(part));

        /// <summary>Whether a surface has holes in it wider than a hair. (<see cref="IsOpen"/> also counts edges that are only divided differently on their two sides.)</summary>
        internal static bool HasHoles(Part part)
        {
            if (!IsOpen(part)) return false;
            var rims = Rims(part);
            return HoleLoops(rims).Exists(loop => !Hair(loop, rims));
        }

        // The holes to fill. (With this many loops the mesh is a heap of loose sheets: to look each over would take long.)
        const int LoopsLookedOver = 500;

        static List<List<Vector3>> Holes(List<(Vector3, Vector3)> rims)
        {
            var loops = HoleLoops(rims);
            return loops.Count > LoopsLookedOver ? loops : loops.FindAll(loop => !Hair(loop, rims));
        }

        // Whether a loop goes round no more than a hair: as good as nothing, or all along it another rim runs back beside it.
        static bool Hair(List<Vector3> loop, List<(Vector3, Vector3)> rims)
        {
            float length = (loop[0] - loop[^1]).magnitude;
            for (int i = 1; i < loop.Count; i++) length += (loop[i] - loop[i - 1]).magnitude;
            if (Enclosed(loop) < OnEdge * length) return true;
            // (Without the line from its end to its start: where hairs meet, a loop need not come back to where it began.)
            for (int i = 0; i + 1 < loop.Count; i++)
            {
                Vector3 a = loop[i], ab = loop[i + 1] - a;
                // (A loop runs against its rims, so the one beside it on the other side runs along with it.)
                if (ab.sqrMagnitude < 4f * Gap * Gap) continue;
                for (int k = 1; k < 4; k++)
                    if (!rims.Exists(rim => Vector3.Dot(rim.Item2 - rim.Item1, ab) > 0f && Beside(rim, a + ab * (k * 0.25f)))) return false;
            }
            return true;
        }

        static bool Beside((Vector3, Vector3) edge, Vector3 point)
        {
            Vector3 along = edge.Item2 - edge.Item1;
            float t = Mathf.Clamp01(Vector3.Dot(point - edge.Item1, along) / Mathf.Max(1e-12f, along.sqrMagnitude));
            return (edge.Item1 + along * t - point).sqrMagnitude < Gap * Gap;
        }
    }
}
