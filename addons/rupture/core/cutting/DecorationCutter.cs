// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Shares decoration out over the pieces of the element or object it sits on. What hangs together and is small goes
    /// whole to one piece; what is long is divided along the lines where the nearest piece changes, and the
    /// ends that opens are closed.
    /// </summary>
    sealed class DecorationCutter
    {
        const float Weld = 1e-4f;        // corners nearer than this are the same place

        internal readonly struct Corner : IEquatable<Corner>
        {
            public readonly Vector3 position, normal;
            public readonly Vector4 tangent;
            public readonly Vector2 uv;
            public readonly Color colour;

            public Corner(Vector3 position, Vector3 normal, Vector4 tangent, Vector2 uv, Color colour)
            { this.position = position; this.normal = normal; this.tangent = tangent; this.uv = uv; this.colour = colour; }

            public static Corner Between(in Corner a, in Corner b, float t) => new(
                Vector3.Lerp(a.position, b.position, t), Vector3.Lerp(a.normal, b.normal, t).normalized,
                new Vector4(Mathf.Lerp(a.tangent.x, b.tangent.x, t), Mathf.Lerp(a.tangent.y, b.tangent.y, t), Mathf.Lerp(a.tangent.z, b.tangent.z, t), a.tangent.w),
                Vector2.Lerp(a.uv, b.uv, t), Color.Lerp(a.colour, b.colour, t));

            // (Comes out the same from either end, to the last bit.)
            public static Corner Middle(in Corner a, in Corner b)
            {
                Vector4 t = (a.tangent + b.tangent) * 0.5f;
                return new Corner((a.position + b.position) * 0.5f, (a.normal + b.normal).normalized, new Vector4(t.x, t.y, t.z, a.tangent.w),
                    (a.uv + b.uv) * 0.5f, (a.colour + b.colour) * 0.5f);
            }

            public bool Equals(Corner other) =>
                position.Equals(other.position) && normal.Equals(other.normal) && tangent.Equals(other.tangent) && uv.Equals(other.uv) && colour.Equals(other.colour);
            public override bool Equals(object obj) => obj is Corner c && Equals(c);
            public override int GetHashCode() => HashCode.Combine(position, normal, uv);
        }

        internal struct Triangle
        {
            public Corner a, b, c;
            public int material, piece;
            public bool cap;   // closes an end that dividing opened: not there while the element is whole

            public Triangle Moved(Func<Vector3, Vector3> to)
            {
                Corner At(in Corner from) => new(to(from.position), from.normal, from.tangent, from.uv, from.colour);
                var t = this;
                t.a = At(a); t.b = At(b); t.c = At(c);
                return t;
            }
        }

        readonly Func<Vector3, int> pieceNear;
        readonly float coarse;       // no side longer than this in a run that is divided, so no piece under its middle is missed, m
        readonly Dictionary<Vector3Int, int> known = new();

        /// <summary>Every triangle as it was given, in the element's space.</summary>
        public readonly List<Triangle> plain = new();

        /// <summary>Every triangle with the piece it goes with.</summary>
        public readonly List<Triangle> shared = new();

        /// <summary>Initializes a new instance of the <see cref="DecorationCutter"/> class.</summary>
        /// <param name="pieceNear">The piece nearest to a point of the element.</param>
        /// <param name="coarse">How fine a long run is looked over for the pieces under it, m: less than the pieces are across.</param>
        public DecorationCutter(Func<Vector3, int> pieceNear, float coarse = 0.2f)
        {
            this.pieceNear = pieceNear;
            this.coarse = coarse;
        }

        /// <summary>Shares out one mesh.</summary>
        /// <param name="triangles">What it is made of, in the element's space (see <see cref="Read"/>).</param>
        /// <param name="wholeBelow">A part no longer than this goes whole to one piece, m.</param>
        public void Add(List<Triangle> triangles, float wholeBelow)
        {
            if (triangles.Count == 0) return;
            plain.AddRange(triangles);
            var box = Box(triangles);
            if (Longest(box) <= wholeBelow) { Give(triangles, pieceNear(box.center)); return; }
            foreach (var part in Parts(triangles))
            {
                box = Box(part);
                if (Longest(box) <= wholeBelow) Give(part, pieceNear(box.center));
                else Divide(part);
            }
        }

        void Give(List<Triangle> part, int piece)
        {
            foreach (var t in part) shared.Add(new Triangle { a = t.a, b = t.b, c = t.c, material = t.material, piece = piece });
        }

        /// <summary>Reads a mesh's triangles into the space of what it sits on. (On the main thread: the rest runs on any.)</summary>
        /// <param name="mesh">The decoration's mesh.</param>
        /// <param name="to">From its space to that of what it sits on.</param>
        /// <param name="material">The number of each sub-mesh's material; below zero, that sub-mesh is left out.</param>
        public static List<Triangle> Read(Mesh mesh, Matrix4x4 to, Func<int, int> material)
        {
            var placed = new PlacedMesh(mesh, to);
            var corners = new Corner[placed.Count];
            for (int i = 0; i < corners.Length; i++) corners[i] = new Corner(placed.Position(i), placed.Normal(i), placed.Tangent(i), placed.Uv(i), placed.Colour(i));
            var read = new List<Triangle>();
            for (int sub = 0; sub < placed.Subs; sub++)
            {
                int number = material(sub);
                if (number < 0) continue;
                var at = placed.Triangles(sub);
                for (int i = 0; i < at.Length; i += 3) read.Add(new Triangle { a = corners[at[i]], b = corners[at[i + 1]], c = corners[at[i + 2]], material = number });
            }
            return read;
        }

        static Bounds Box(List<Triangle> triangles)
        {
            var box = new Bounds(triangles[0].a.position, Vector3.zero);
            foreach (var t in triangles) { box.Encapsulate(t.a.position); box.Encapsulate(t.b.position); box.Encapsulate(t.c.position); }
            return box;
        }

        static float Longest(Bounds box) => Mathf.Max(box.size.x, box.size.y, box.size.z);

        static Vector3Int Place(Vector3 p) => Vector3Int.RoundToInt(p / Weld);

        // The parts that hang together: triangles that share a corner, whatever their material.
        static List<List<Triangle>> Parts(List<Triangle> triangles)
        {
            var up = new int[triangles.Count];
            for (int i = 0; i < up.Length; i++) up[i] = i;
            int Top(int i)
            {
                while (up[i] != i) i = up[i] = up[up[i]];
                return i;
            }
            var first = new Dictionary<Vector3Int, int>();
            void Meet(int i, Vector3 p)
            {
                if (first.TryGetValue(Place(p), out int other)) up[Top(i)] = Top(other);
                else first[Place(p)] = i;
            }
            for (int i = 0; i < up.Length; i++) { Meet(i, triangles[i].a.position); Meet(i, triangles[i].b.position); Meet(i, triangles[i].c.position); }
            var parts = new List<List<Triangle>>();
            var partOf = new Dictionary<int, List<Triangle>>();
            for (int i = 0; i < up.Length; i++)
            {
                if (!partOf.TryGetValue(Top(i), out var part)) { partOf[Top(i)] = part = new List<Triangle>(); parts.Add(part); }
                part.Add(triangles[i]);
            }
            return parts;
        }

        int PieceAt(Vector3 p)
        {
            var place = Place(p);
            if (!known.TryGetValue(place, out int piece)) known[place] = piece = pieceNear(p);
            return piece;
        }

        // (It depends on the side alone, so two triangles that share one always agree and no gap opens between them.)
        bool Halve(in Corner a, in Corner b) => (a.position - b.position).sqrMagnitude > coarse * coarse;

        // Where along a side the nearest piece changes, looked for from the same end by both triangles that have it.
        Corner Change(in Corner a, in Corner b)
        {
            var p = Place(a.position); var q = Place(b.position);
            bool turned = p.x != q.x ? p.x > q.x : p.y != q.y ? p.y > q.y : p.z > q.z;
            Corner from = turned ? b : a, to = turned ? a : b;
            int piece = PieceAt(from.position);
            float low = 0f, high = 1f;
            for (int i = 0; i < 9; i++)
            {
                float t = (low + high) * 0.5f;
                if (pieceNear(Vector3.Lerp(from.position, to.position, t)) == piece) low = t; else high = t;
            }
            return Corner.Between(from, to, (low + high) * 0.5f);
        }

        // Cuts a triangle along the line between the pieces its corners lie by.
        void Part(Triangle t, List<Triangle> into)
        {
            Corner a = t.a, b = t.b, c = t.c;
            int pa = PieceAt(a.position), pb = PieceAt(b.position), pc = PieceAt(c.position), material = t.material;
            void Out(in Corner x, in Corner y, in Corner z, int piece) => into.Add(new Triangle { a = x, b = y, c = z, material = material, piece = piece });
            if (pa == pb && pb == pc) { Out(a, b, c, pa); return; }
            // Turned so that a is the one that differs.
            if (pa == pb) (a, b, c, pa, pb, pc) = (c, a, b, pc, pa, pb);
            else if (pa == pc) (a, b, c, pa, pb, pc) = (b, c, a, pb, pc, pa);
            Corner ab = Change(a, b), ca = Change(a, c);
            if (pb == pc)
            {
                Out(a, ab, ca, pa); Out(ab, b, c, pb); Out(ab, c, ca, pb);
                return;
            }
            Corner bc = Change(b, c), middle = Corner.Between(Corner.Middle(a, b), c, 1f / 3f);
            Out(a, ab, middle, pa); Out(a, middle, ca, pa);
            Out(b, bc, middle, pb); Out(b, middle, ab, pb);
            Out(c, ca, middle, pc); Out(c, middle, bc, pc);
        }

        void Divide(List<Triangle> part)
        {
            bool closed = OpenSides(part).Count == 0;
            var finer = new List<Triangle>(part.Count * 2);
            foreach (var t in part) Refine(t, finer);
            var byPiece = new SortedDictionary<int, List<Triangle>>();
            var cut = new List<Triangle>(finer.Count);
            foreach (var t in finer) Part(t, cut);
            foreach (var t in cut)
            {
                if (!byPiece.TryGetValue(t.piece, out var own)) byPiece[t.piece] = own = new List<Triangle>();
                own.Add(t);
            }
            foreach (var own in byPiece.Values)
            {
                shared.AddRange(own);
                // (Icing laid on as a sheet has no inside to close.)
                if (closed && byPiece.Count > 1) Close(own);
            }
        }

        // Cuts a triangle until no side is long. One that is long every way is quartered; one with a short side
        // is cut across, like a ladder, so its short side stays as it is.
        void Refine(Triangle t, List<Triangle> into)
        {
            Corner a = t.a, b = t.b, c = t.c;
            int material = t.material;
            bool ab = Halve(a, b), bc = Halve(b, c), ca = Halve(c, a);
            if (ab && bc && ca)
            {
                Corner mab = Corner.Middle(a, b), mbc = Corner.Middle(b, c), mca = Corner.Middle(c, a);
                Refine(new Triangle { a = a, b = mab, c = mca, material = material }, into);
                Refine(new Triangle { a = mab, b = b, c = mbc, material = material }, into);
                Refine(new Triangle { a = mca, b = mbc, c = c, material = material }, into);
                Refine(new Triangle { a = mab, b = mbc, c = mca, material = material }, into);
                return;
            }
            // Turned so that the short side is across from a.
            if (!ab && (bc || ca)) (a, b, c) = (c, a, b);
            else if (!ca && (ab || bc)) (a, b, c) = (b, c, a);
            Ladder(Along(a, b), Along(a, c), material, into);
        }

        // Cuts across between two sides that start at one corner, as evenly along the one as along the other.
        static void Ladder(List<Corner> left, List<Corner> right, int material, List<Triangle> into)
        {
            void Out(in Corner x, in Corner y, in Corner z) => into.Add(new Triangle { a = x, b = y, c = z, material = material });
            Out(left[0], left[1], right[1]);
            int i = 1, k = 1;
            while (i < left.Count - 1 || k < right.Count - 1)
            {
                bool stepLeft = k == right.Count - 1 || (i < left.Count - 1 && (i + 1) * (right.Count - 1) <= (k + 1) * (left.Count - 1));
                if (stepLeft) { Out(left[i], left[i + 1], right[k]); i++; }
                else { Out(left[i], right[k + 1], right[k]); k++; }
            }
        }

        // A side as the corners it is cut at, its ends included.
        List<Corner> Along(in Corner a, in Corner b)
        {
            var at = new List<Corner> { a };
            void Up(in Corner x, in Corner y)
            {
                if (!Halve(x, y)) { at.Add(y); return; }
                var middle = Corner.Middle(x, y);
                Up(x, middle); Up(middle, y);
            }
            Up(a, b);
            return at;
        }

        // The sides only one triangle has, by where they start.
        static List<(Corner from, Corner to, int material)> OpenSides(List<Triangle> triangles)
        {
            var sides = new Dictionary<(Vector3Int, Vector3Int), (Corner, Corner, int)>();
            void Side(in Corner a, in Corner b, int material)
            {
                var from = Place(a.position); var to = Place(b.position);
                if (from == to || sides.Remove((to, from))) return;
                sides[(from, to)] = (a, b, material);
            }
            foreach (var t in triangles) { Side(t.a, t.b, t.material); Side(t.b, t.c, t.material); Side(t.c, t.a, t.material); }
            return new List<(Corner, Corner, int)>(sides.Values);
        }

        // Closes the ends dividing opened: each ring of open sides gets a lid, a fan round its middle.
        void Close(List<Triangle> own)
        {
            var from = new Dictionary<Vector3Int, List<(Corner from, Corner to, int material)>>();
            var open = OpenSides(own);
            foreach (var side in open)
            {
                var place = Place(side.from.position);
                if (!from.TryGetValue(place, out var there)) from[place] = there = new List<(Corner, Corner, int)>();
                there.Add(side);
            }
            foreach (var start in open)
            {
                var ring = new List<(Corner from, Corner to, int material)>();
                var first = Place(start.from.position);
                var at = first;
                while (from.TryGetValue(at, out var next) && next.Count > 0)
                {
                    var side = next[^1];
                    next.RemoveAt(next.Count - 1);
                    ring.Add(side);
                    at = Place(side.to.position);
                    if (at == first) break;
                }
                if (ring.Count >= 3 && at == first) Lid(ring, own[0].piece);
            }
        }

        void Lid(List<(Corner from, Corner to, int material)> ring, int piece)
        {
            Vector3 middle = Vector3.zero, normal = Vector3.zero;
            Vector2 uv = Vector2.zero;
            Color colour = Color.clear;
            foreach (var side in ring) { middle += side.from.position; uv += side.from.uv; colour += side.from.colour; }
            middle /= ring.Count; uv /= ring.Count; colour /= ring.Count;
            // (The lid runs round the other way than the sides it closes.)
            foreach (var side in ring) normal += Vector3.Cross(side.to.position - middle, side.from.position - middle);
            normal.Normalize();
            var (across, _) = Geometry.Sideways(normal);
            var tangent = new Vector4(across.x, across.y, across.z, 1f);
            var centre = new Corner(middle, normal, tangent, uv, colour);
            foreach (var side in ring)
                shared.Add(new Triangle
                {
                    a = new Corner(side.to.position, normal, tangent, side.to.uv, side.to.colour),
                    b = new Corner(side.from.position, normal, tangent, side.from.uv, side.from.colour),
                    c = centre, material = side.material, piece = piece, cap = true
                });
        }
    }
}
