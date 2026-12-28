// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Cutting with a shape instead of one plane: a box, a cylinder, a wedge, any convex mesh.
    public static partial class MeshSlicer
    {
        /// <summary>
        /// The planes that bound a convex shape, facing outward: one for each of the mesh's faces, without
        /// repeats. A mesh that is not convex is taken as the convex shape wrapped round it (its hollows are
        /// filled), as far as its own faces and its bounding box describe that.
        /// </summary>
        /// <param name="shape">The shape's mesh. It must be readable.</param>
        /// <param name="toSpace">From the mesh's own space to the space the planes are wanted in.</param>
        /// <returns>The planes, normals pointing out of the shape.</returns>
        public static List<Plane> HullPlanes(Mesh shape, Matrix4x4 toSpace)
        {
            var planes = new List<Plane>();
            if (!shape || !shape.isReadable) return planes;
            var v = shape.vertices;
            var t = shape.triangles;
            Bounds box = shape.bounds;
            float size = Mathf.Max(1e-6f, box.size.magnitude), slack = size * 1e-4f;
            var seen = new HashSet<Vector4>();
            var normals = toSpace.inverse.transpose;
            void Add(Vector3 n, Vector3 on)
            {
                float d = Vector3.Dot(n, on);
                // (The same face met again, as the next triangle of a flat side.)
                if (!seen.Add(new Vector4(Mathf.Round(n.x * 500f), Mathf.Round(n.y * 500f), Mathf.Round(n.z * 500f), Mathf.Round(d / slack * 0.1f)))) return;
                // A face of the convex shape has the whole mesh behind it.
                foreach (var p in v) if (Vector3.Dot(n, p) - d > slack) return;
                Vector3 normal = normals.MultiplyVector(n).normalized;
                planes.Add(new Plane(normal, toSpace.MultiplyPoint3x4(on)));
            }
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 n = Vector3.zero; n[axis] = 1f;
                Add(n, box.max);
                Add(-n, box.min);
            }
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], n = Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a);
                if (n.sqrMagnitude > 1e-18f) Add(n.normalized, a);
            }
            return planes;
        }

        /// <summary>
        /// Cut a closed part with a convex shape given as its planes (see <see cref="HullPlanes"/>): what lies
        /// inside all of them, and what lies outside as one part with the shape's faces as the walls of the
        /// hole. Thread-safe.
        /// </summary>
        /// <param name="part">The closed part to cut.</param>
        /// <param name="planes">The shape's planes, normals pointing out, in the part's space.</param>
        /// <param name="inside">What lay inside the shape. Empty when the shape misses the part.</param>
        /// <param name="outside">What lay outside it. Empty when the part lies wholly inside.</param>
        /// <param name="blocks">The convex blocks the outside was cut off in: together they are the outside, and each can have a convex collider.</param>
        /// <returns>True when the shape cut the part: there is something inside and something outside.</returns>
        public static bool Carve(Part part, IReadOnlyList<Plane> planes, out Part inside, out Part outside, out List<Part> blocks)
        {
            blocks = new List<Part>();
            outside = new Part();
            // The faces the cutting makes go in a list of their own. (Told by where they lie, a wall of an earlier
            // hole would pass for one of them when it lies in the same plane: two holes drilled at one height.)
            var rest = new Part(3);
            rest.Add(part);
            var cutOff = new List<Part>();
            foreach (var plane in planes)
            {
                if (Slice(rest, plane, out var above, out var below)) { cutOff.Add(above); rest = below; }
                else if (Side(rest, plane) > 0f) { cutOff.Clear(); outside = part; inside = new Part(); return false; }
            }
            if (cutOff.Count == 0) { inside = part; return false; }
            // The outside is the blocks joined: their surfaces, the inside faces they had before, and the shape's
            // faces as the hole's walls. The faces the blocks were cut off from each other along are left out.
            foreach (var block in cutOff)
            {
                outside.Add(block);
                blocks.Add(InTwoLists(block));
            }
            var walls = rest.tris[2];
            for (int i = 0; i + 2 < walls.Count; i += 3) Add3(outside.Inside, walls[i], walls[i + 2], walls[i + 1]);
            inside = InTwoLists(rest);
            Mend(outside);
            return true;
        }

        // A part whose cut faces are inside faces like the others.
        static Part InTwoLists(Part part)
        {
            var two = new Part();
            two.Add(part);
            two.Inside.AddRange(part.tris[2]);
            return two;
        }

        // Which side of a plane a part it does not cross lies on: above (+) or below (-).
        internal static float Side(Part part, Plane plane)
        {
            float sum = 0f;
            foreach (var t in part.tris) foreach (var p in t) sum += plane.GetDistanceToPoint(p);
            return sum;
        }

        /// <summary>Whether a point lies inside a closed part.</summary>
        /// <param name="part">The closed part.</param>
        /// <param name="point">The point, in the part's space.</param>
        /// <returns>True when it is inside.</returns>
        public static bool Contains(Part part, Vector3 point)
        {
            // A ray from the point leaves a closed solid once more than it enters when it starts inside. (Its
            // direction is an odd one, so that it runs along no face or edge of an ordinary mesh.)
            var ray = new Vector3(0.5377f, 0.6841f, 0.4927f);
            int crossings = 0;
            foreach (var t in part.tris)
                for (int i = 0; i + 2 < t.Count; i += 3) if (GoesThrough(point, ray, t[i], t[i + 1], t[i + 2])) crossings++;
            return (crossings & 1) == 1;
        }

        // Whether a ray goes through a triangle, on its way out from where it begins.
        static bool GoesThrough(Vector3 point, Vector3 ray, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(ray, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-12f) return false;
            Vector3 from = point - a;
            float u = Vector3.Dot(from, p) / det;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(from, ab);
            float v = Vector3.Dot(ray, q) / det;
            return v >= 0f && u + v <= 1f && Vector3.Dot(ac, q) / det > 0f;
        }

        // Blocks cut off one after another do not share every corner along the lines they part on: a later cut
        // puts a corner in the middle of an earlier block's edge. Such an edge is given that corner too (its
        // triangle parted there), so the joined surface is closed edge to edge.
        static void Mend(Part part)
        {
            var parted = new HashSet<(int, int)>();
            var between = new List<(float along, Vector3 point)>();
            for (int pass = 0; pass < 4; pass++)
            {
                var open = LooseEdges(part);
                var corners = new Dictionary<Vector3Int, Vector3>();
                foreach (var (list, at, edge) in open)
                {
                    var t = part.tris[list];
                    Vector3 from = t[at + edge], to = t[at + (edge + 1) % 3];
                    corners[Key(from)] = from;
                    corners[Key(to)] = to;
                }

                // One edge of a triangle at a time: what its parts still lack is seen to in the next pass.
                parted.Clear();
                foreach (var (list, at, edge) in open)
                    if (!parted.Contains((list, at)) && PartAt(part.tris[list], at, edge, corners.Values, between)) parted.Add((list, at));
                if (parted.Count == 0) return;
            }
        }

        // The edges that no triangle on the other side has too: in which list, of which triangle, and which of its three.
        static Dictionary<(Vector3Int, Vector3Int), (int list, int at, int edge)>.ValueCollection LooseEdges(Part part)
        {
            var open = new Dictionary<(Vector3Int, Vector3Int), (int list, int at, int edge)>();
            for (int s = 0; s < 2; s++)
            {
                var t = part.tris[s];
                for (int i = 0; i + 2 < t.Count; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3Int a = Key(t[i + e]), b = Key(t[i + (e + 1) % 3]);
                        if (a != b && !open.Remove((b, a))) open[(a, b)] = (s, i, e);
                    }
            }

            return open.Values;
        }

        // Parts a triangle where corners lie on one of its edges: it becomes a fan from the corner opposite, the first part in its
        // place, the rest added. False: there are none.
        static bool PartAt(List<Vector3> t, int at, int edge, IEnumerable<Vector3> corners, List<(float along, Vector3 point)> between)
        {
            const float Near = 1e-4f;
            Vector3 a = t[at + edge], b = t[at + (edge + 1) % 3], c = t[at + (edge + 2) % 3], ab = b - a;
            float length = ab.magnitude;
            if (length < Near * 2f) return false;
            Vector3 dir = ab / length;
            between.Clear();
            foreach (var p in corners)
            {
                float along = Vector3.Dot(p - a, dir);
                if (along > Near && along < length - Near && (p - a - dir * along).sqrMagnitude < Near * Near) between.Add((along, p));
            }

            if (between.Count == 0) return false;
            between.Sort((x, y) => x.along.CompareTo(y.along));
            between.Add((length, b));
            t[at] = a; t[at + 1] = between[0].point; t[at + 2] = c;
            for (int k = 1; k < between.Count; k++) { t.Add(between[k - 1].point); t.Add(between[k].point); t.Add(c); }
            return true;
        }
    }
}
