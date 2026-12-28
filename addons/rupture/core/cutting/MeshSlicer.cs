// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Splits a closed mesh along a plane into two closed meshes and caps the cut. Submesh 0 keeps the
    /// outer surface, submesh 1 holds inside faces (the cut caps and any inside faces already there).
    /// Caps handle several loops and holes (a cut through a wall along its face, across a window).
    /// Output is a flat-shaded triangle soup with box-projected UVs, which is what grey-box pieces need.
    /// </summary>
    public static partial class MeshSlicer
    {
        const float Eps = 1e-5f;

        /// <summary>Read a mesh into per-submesh triangle soup. Submeshes past 1 fold into inside.</summary>
        public static Part FromMesh(Mesh mesh)
        {
            var part = new Part();
            var v = mesh.vertices;
            part.Outside.Capacity = (int)mesh.GetIndexCount(0);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var dst = part.tris[Mathf.Min(s, 1)];
                foreach (int i in MeshTriangles.Of(mesh, s)) dst.Add(v[i]);
            }
            return part;
        }

        /// <summary>A closed box, outer surface only.</summary>
        public static Part Box(Vector3 centre, Vector3 size)
        {
            var part = new Part();
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => centre + Vector3.Scale(h, new Vector3(x, y, z));
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { (b, d) = (d, b); }
                part.Outside.AddRange(new[] { a, b, c, a, c, d });
            }
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back);
            return part;
        }

        /// <summary>The volume a closed mesh encloses, m3.</summary>
        public static float Volume(Mesh mesh) => Volume(FromMesh(mesh));

        /// <summary>The volume a closed part encloses, m3.</summary>
        public static float Volume(Part part)
        {
            double v = 0;
            foreach (var t in part.tris)
                for (int i = 0; i < t.Count; i += 3)
                    v += Vector3.Dot(t[i], Vector3.Cross(t[i + 1], t[i + 2]));
            return Mathf.Abs((float)(v / 6.0));
        }

        /// <summary>How large the surface of a part is, m2.</summary>
        /// <param name="part">The part, closed or not.</param>
        /// <returns>All its faces together.</returns>
        internal static float Area(Part part)
        {
            float area = 0f;
            foreach (var t in part.tris) for (int i = 0; i + 2 < t.Count; i += 3) area += Area(t[i], t[i + 1], t[i + 2]);
            return area;
        }

        static float Area(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).magnitude * 0.5f;

        // Any unit direction at right angles to a unit normal.
        static Vector3 Across(Vector3 normal)
        {
            var side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right);
            return side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
        }

        /// <summary>Centre of mass of the closed solid (uniform density).</summary>
        public static Vector3 Centroid(Part part)
        {
            double v = 0;
            Vector3 c = Vector3.zero;
            foreach (var t in part.tris)
                for (int i = 0; i < t.Count; i += 3)
                {
                    float tv = Vector3.Dot(t[i], Vector3.Cross(t[i + 1], t[i + 2]));
                    v += tv;
                    c += tv * (t[i] + t[i + 1] + t[i + 2]) / 4f;
                }
            return Mathf.Abs((float)v) < 1e-12f ? Vector3.zero : c / (float)v;
        }

        /// <summary>Cross-section area of a part on a plane (what a blade must remove).</summary>
        public static float SectionArea(Part part, Plane plane)
        {
            var segs = new List<(Vector3, Vector3)>();
            var above = new Part();
            var below = new Part();
            SplitTriangles(part, plane, above, below, segs);
            var loops = new Outlines(segs).Loops;
            if (loops.Count == 0) return 0f;
            var caps = Cap(loops, plane.normal);
            float area = 0;
            for (int i = 0; i < caps.Count; i += 3)
                area += Area(caps[i], caps[i + 1], caps[i + 2]);
            return area;
        }

        /// <summary>Split a closed part. Returns false if the plane misses it. One that passes between two bits that do not touch parts them.</summary>
        public static bool Slice(Part part, Plane plane, out Part above, out Part below)
        {
            bool cut = Slice(part, plane, out above, out below, out bool clean);
            // (Where the outline of the cut does not close, the plane runs along corners: a hair beside them it does.)
            for (int i = 1; i < Nudges.Length && !clean; i++)
            {
                bool moved = Slice(part, new Plane(plane.normal, plane.distance + Nudges[i]), out var over, out var under, out bool closed);
                if (!moved || (cut && !closed)) continue;
                (above, below, cut, clean) = (over, under, true, closed);
            }
            return cut;
        }

        // How far a plane is moved, in turn, to get it off the corners it runs along (m).
        internal static readonly float[] Nudges = { 0f, 1e-4f, -1e-4f, 3e-4f, -3e-4f };

        // (clean: every outline of the cut closed and was covered, so both sides are closed if the part was. Then a
        // false with something on both sides says that only a hair joined them.)
        internal static bool Slice(Part part, Plane plane, out Part above, out Part below, out bool clean, bool close = false)
        {
            clean = true;
            // (The faces of the cut go in the last list: the inside faces, or that of the faces a shape made.)
            int lists = part.tris.Length;
            above = new Part(lists);
            below = new Part(lists);
            // (Room for all of it either side: a list that grows as it fills copies itself over and over.)
            for (int s = 0; s < lists; s++) { above.tris[s].Capacity = part.tris[s].Count + 64; below.tris[s].Capacity = part.tris[s].Count + 64; }
            var segs = new List<(Vector3, Vector3)>();
            SplitTriangles(part, plane, above, below, segs);
            if (above.Empty || below.Empty) return false;
            // Nothing crosses the plane: it passes between bits that do not touch (the two arms of a U), each whole on its side.
            if (segs.Count == 0) return true;
            var cut = new Outlines(segs, close);
            if (cut.Loops.Count == 0)
            {
                // (Clean if all that crosses is a hair between two bits: there is nothing to cover.)
                var across = new Bounds(segs[0].Item1, Vector3.zero);
                foreach (var (p, q) in segs) { across.Encapsulate(p); across.Encapsulate(q); }
                clean = cut.Lost < 1e-3f * across.size.sqrMagnitude;
                return false;
            }
            var caps = Cap(cut.Loops, plane.normal, out int outlines, out float enclosed, out float bare);
            clean = cut.Lost + bare < 1e-3f * enclosed;
            // One island cut along one outline leaves one island either side: every bit of a side reaches the
            // cut, and the cut is one face. So the sides need not be searched for islands.
            above.oneIsland = below.oneIsland = part.oneIsland && cut.Whole && outlines == 1;
            for (int i = 0; i < caps.Count; i += 3)
            {
                Vector3 a = caps[i], b = caps[i + 1], c = caps[i + 2];
                // The part below gets a cap facing +normal, the part above one facing -normal.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), plane.normal) < 0) (b, c) = (c, b);
                Add3(below.tris[lists - 1], a, b, c);
                var under = above.tris[lists - 1];
                under.Add(a); under.Add(c); under.Add(b);
            }
            return true;
        }

        static void SplitTriangles(Part part, Plane plane, Part above, Part below, List<(Vector3, Vector3)> segs)
        {
            var flat = new List<(Vector3, Vector3)>();
            for (int s = 0; s < part.tris.Length; s++)
            {
                var t = part.tris[s];
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 a = t[i], b = t[i + 1], c = t[i + 2];
                    float da = D(plane, a), db = D(plane, b), dc = D(plane, c);
                    bool under = da < 0f || db < 0f || dc < 0f, over = da > 0f || db > 0f || dc > 0f;
                    if (under && over)
                    {
                        ClipTriangle(a, b, c, new Vector3(da, db, dc), above.tris[s], below.tris[s], segs);
                        continue;
                    }
                    bool isBelow = under || (!over && LooksAlong(plane, a, b, c));
                    Add3((isBelow ? below : above).tris[s], a, b, c);
                    if (isBelow) AddFlat(flat, a, b, c, da == 0, db == 0, dc == 0);
                }
            }
            // Of the edges that lie in the plane, the cut's outline runs along those the part below is still open at.
            segs.AddRange(Unmatched(flat));
        }

        // (A triangle that lies in the plane already closes the side its normal points away from.)
        static bool LooksAlong(Plane plane, Vector3 a, Vector3 b, Vector3 c) => Vector3.Dot(Vector3.Cross(b - a, c - a), plane.normal) > 0;

        // The edges of a triangle that lie in the plane, given which of its corners do.
        static void AddFlat(List<(Vector3, Vector3)> flat, Vector3 a, Vector3 b, Vector3 c, bool onA, bool onB, bool onC)
        {
            if (onA && onB) flat.Add((a, b));
            if (onB && onC) flat.Add((b, c));
            if (onC && onA) flat.Add((c, a));
        }

        static float D(Plane p, Vector3 v)
        {
            float d = p.GetDistanceToPoint(v);
            return Mathf.Abs(d) < Eps ? 0f : d;
        }

        [System.ThreadStatic] static List<Vector3> clipUp;
        [System.ThreadStatic] static List<Vector3> clipDown;
        [System.ThreadStatic] static List<Vector3> clipOn;

        static void Add3(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c)
        {
            list.Add(a); list.Add(b); list.Add(c);
        }

        // One side of a triangle: where it begins, and where it goes through the plane.
        static void ClipSide(Vector3 p, Vector3 q, float dp, float dq, List<Vector3> up, List<Vector3> dn, List<Vector3> onPlane)
        {
            if (dp >= 0) up.Add(p);
            if (dp <= 0) dn.Add(p);
            if (dp == 0) onPlane.Add(p);
            bool goesThrough = (dp > 0 && dq < 0) || (dp < 0 && dq > 0);
            if (!goesThrough) return;
            var x = Crossing(p, q, dp, dq);
            up.Add(x);
            dn.Add(x);
            onPlane.Add(x);
        }

        // (off: how far each of its corners is from the plane, below 0 under it.)
        static void ClipTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 off, List<Vector3> above, List<Vector3> below, List<(Vector3, Vector3)> segs)
        {
            // (Lists kept for each thread: a mesh has thousands of triangles to clip, and each would make five.)
            var up = clipUp ??= new List<Vector3>(4);
            var dn = clipDown ??= new List<Vector3>(4);
            var onPlane = clipOn ??= new List<Vector3>(2);
            up.Clear(); dn.Clear(); onPlane.Clear();
            ClipSide(a, b, off.x, off.y, up, dn, onPlane);
            ClipSide(b, c, off.y, off.z, up, dn, onPlane);
            ClipSide(c, a, off.z, off.x, up, dn, onPlane);
            Fan(up, above);
            Fan(dn, below);
            if (onPlane.Count == 2) segs.Add((onPlane[0], onPlane[1]));
        }

        // Where an edge crosses the plane, worked out from its two ends in a fixed order, so the two
        // triangles that share the edge get exactly the same point and the cap's outline closes.
        static Vector3 Crossing(Vector3 p, Vector3 q, float dp, float dq)
        {
#pragma warning disable S1244 // an exact order of the two ends is the point: equal coordinates fall through to the next
            bool swap = p.x != q.x ? p.x > q.x : p.y != q.y ? p.y > q.y : p.z > q.z;
#pragma warning restore S1244
            if (swap) { (p, q) = (q, p); (dp, dq) = (dq, dp); }
            return Vector3.Lerp(p, q, dp / (dp - dq));
        }

        static void Fan(List<Vector3> poly, List<Vector3> dst)
        {
            for (int i = 1; i + 1 < poly.Count; i++)
            {
                if (Vector3.Cross(poly[i] - poly[0], poly[i + 1] - poly[0]).sqrMagnitude < 1e-14f) continue;
                dst.Add(poly[0]); dst.Add(poly[i]); dst.Add(poly[i + 1]);
            }
        }

        static Vector3Int Key(Vector3 p) =>
            new(Mathf.RoundToInt(p.x * 2e4f), Mathf.RoundToInt(p.y * 2e4f), Mathf.RoundToInt(p.z * 2e4f));
    }
}
