// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Hexagon: a honeycomb of six-sided cells that run right through along the axis.
    public static partial class Fracture
    {
        const float HexagonArea = 2.598f;     // of one with sides of 1
        const float Root3 = 1.7320508f;       // from the middle of one to that beside it, with sides of 1
        const float UsualJitter = 0.15f;
        const float SmallestCell = 0.01f;     // m a side: closer middles than that cannot be told apart
        const int MostCells = 1000;           // as many as Pieces goes to
        const float Hair = 5e-4f;             // m: thinner than this a sliver is nothing to join, and is left out

        // The two directions across the axis, and how far the bounds reach in each.
        static (Vector3 u, Vector3 v, float w, float h) Across(Bounds b, FractureSettings s)
        {
            var (u, v) = Geometry.Sideways(s.AxisVector);
            return (u, v, Mathf.Abs(Vector3.Dot(b.size, Geometry.Abs(u))), Mathf.Abs(Vector3.Dot(b.size, Geometry.Abs(v))));
        }

        /// <summary>The length of one side of the cells a honeycomb is cut in, m: its cell size, or what gives about as many cells as pieces are asked.</summary>
        /// <param name="b">The bounds of what is cut.</param>
        /// <param name="s">The settings.</param>
        internal static float HexagonSide(Bounds b, FractureSettings s)
        {
            var (_, _, w, h) = Across(b, s);
            float SideFor(int count) => Mathf.Sqrt(Mathf.Max(1e-8f, w * h) / Mathf.Max(1, count) / HexagonArea);
            return s.cellSize > 0f ? Mathf.Max(s.cellSize, SmallestCell, SideFor(MostCells)) : SideFor(s.pieces);
        }

        /// <summary>About how many cells a honeycomb has over the bounds.</summary>
        /// <param name="b">The bounds of what is cut.</param>
        /// <param name="s">The settings.</param>
        internal static int HexagonCount(Bounds b, FractureSettings s)
        {
            var (_, _, w, h) = Across(b, s);
            float side = HexagonSide(b, s);
            return Mathf.Max(1, Mathf.RoundToInt(w * h / (HexagonArea * side * side)));
        }

        /// <summary>The corners of a cell with its middle here, going round.</summary>
        /// <param name="middle">Its middle.</param>
        /// <param name="side">The length of a side, m.</param>
        /// <param name="s">The settings.</param>
        internal static Vector3[] HexagonAt(Vector3 middle, float side, FractureSettings s)
        {
            var (u, v, _, _) = Across(default, s);
            var corners = new Vector3[6];
            for (int i = 0; i < 6; i++) corners[i] = middle + (u * Mathf.Cos((i + 0.5f) * Mathf.PI / 3f) + v * Mathf.Sin((i + 0.5f) * Mathf.PI / 3f)) * side;
            return corners;
        }

        // The middles of the cells, and of those just outside the bounds, each moved a little when they are not to be alike.
        static List<Vector3> HexSeeds(Bounds b, FractureSettings s, System.Random rng)
        {
            var (u, v, w, h) = Across(b, s);
            float side = HexagonSide(b, s);
            if (s.cellSize > 0f)
            {
                if (side > s.cellSize * 1.0001f)
                    Debug.LogWarning($"Rupture: cells of {s.cellSize:0.###} m a side are too small for {(string.IsNullOrEmpty(s.of) ? "a mesh" : $"'{s.of}'")}, so it is cut in cells of {side:0.###} m: at most {MostCells} fit, none smaller than {SmallestCell} m.");
                return PlacedSeeds(b, s, side);
            }
            // Counted from a corner of the bounds. (A move by a whole cell, or by two rows, changes nothing.)
            float dx = side * Root3, dy = side * 1.5f;
            float right = Mathf.Repeat(Vector3.Dot(s.offset, u), dx), up = Mathf.Repeat(Vector3.Dot(s.offset, v), dy * 2f);
            int edge = s.jitter > UsualJitter ? 2 : 1;
            int rows = Mathf.CeilToInt(h / dy) + 1 + edge, cols = Mathf.CeilToInt(w / dx) + 1 + edge;
            var seeds = new List<Vector3>();
            for (int r = up > 0f ? -edge - 2 : -edge; r < rows; r++)
                for (int c = right > 0f ? -edge - 1 : -edge; c < cols; c++)
                {
                    float x = -w * 0.5f + (c + (r & 1) * 0.5f) * dx + ((float)rng.NextDouble() - 0.5f) * dx * s.jitter;
                    float y = -h * 0.5f + r * dy + ((float)rng.NextDouble() - 0.5f) * dy * s.jitter;
                    seeds.Add(b.center + u * (x + right) + v * (y + up));
                }
            return seeds;
        }

        // The same for cells of a size of their own: counted from the pivot, so they lie where a model expects them
        // whatever the bounds are. What is cut from the object later, or stands beside it in the mesh, has them there too.
        static List<Vector3> PlacedSeeds(Bounds b, FractureSettings s, float side)
        {
            var (u, v, w, h) = Across(b, s);
            float dx = side * Root3, dy = side * 1.5f;
            float x0 = Vector3.Dot(s.offset, u), y0 = Vector3.Dot(s.offset, v);
            float left = Vector3.Dot(b.center, u) - w * 0.5f - x0, low = Vector3.Dot(b.center, v) - h * 0.5f - y0;
            Vector3 along = s.AxisVector * Vector3.Dot(b.center, s.AxisVector);
            var seeds = new List<Vector3>();
            for (int r = Mathf.FloorToInt(low / dy) - 2; r <= Mathf.CeilToInt((low + h) / dy) + 2; r++)
                for (int c = Mathf.FloorToInt(left / dx) - 2; c <= Mathf.CeilToInt((left + w) / dx) + 2; c++)
                {
                    float x = x0 + (c + (r & 1) * 0.5f + (Chance(s.seed, r, c, 0) - 0.5f) * s.jitter) * dx;
                    float y = y0 + (r + (Chance(s.seed, r, c, 1) - 0.5f) * s.jitter) * dy;
                    seeds.Add(along + u * x + v * y);
                }
            return seeds;
        }

        // A number from 0 to 1 that belongs to one cell, whatever else is cut.
        static float Chance(int seed, int row, int column, int which)
        {
            unchecked
            {
                uint n = (uint)seed * 374761393u + (uint)row * 668265263u + (uint)column * 2246822519u + (uint)which * 3266489917u;
                n = (n ^ (n >> 15)) * 2246822519u;
                n = (n ^ (n >> 13)) * 3266489917u;
                return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }

        // The pieces of a honeycomb with the slivers its edge leaves joined to the cells beside them.
        static List<MeshSlicer.Part> WithoutSlivers(List<MeshSlicer.Part> pieces, Bounds b, FractureSettings s)
        {
            if (s.pattern != FracturePattern.Hexagon || s.joinBelow <= 0f) return pieces;
            var groups = SliverGroups(pieces.ConvertAll(p => new List<(MeshSlicer.Part, int)> { (p, 0) }), b, s);
            if (groups.Count > 0) pieces = groups.ConvertAll(g => Join(g.ConvertAll(i => pieces[i])));
            pieces.RemoveAll(p => MeshSlicer.Volume(p) < s.minVolume);
            return pieces;
        }

        // The same for pieces that hold a share of several solids.
        static List<List<(MeshSlicer.Part part, int of)>> WithoutSlivers(List<List<(MeshSlicer.Part part, int of)>> pieces, Bounds b, FractureSettings s)
        {
            if (s.pattern != FracturePattern.Hexagon || s.joinBelow <= 0f) return pieces;
            var groups = SliverGroups(pieces, b, s);
            return groups.Count == 0 ? pieces : groups.ConvertAll(g => Merged(pieces, g));
        }

        // Which pieces go together so that none is a sliver: one whose face across the axis is smaller than the share
        // asked of a whole cell's (of the largest piece's, where no cell is whole) goes with the piece it shares the
        // most of its sides with. Empty: there are none.
        static List<List<int>> SliverGroups(List<List<(MeshSlicer.Part part, int of)>> pieces, Bounds b, FractureSettings s)
        {
            var face = new float[pieces.Count];
            for (int i = 0; i < face.Length; i++) foreach (var (part, _) in pieces[i]) face[i] += FaceAcross(part, s.AxisVector);
            float side = HexagonSide(b, s), least = s.joinBelow * Mathf.Min(Mathf.Max(face), HexagonArea * side * side);
            if (System.Array.TrueForAll(face, f => f >= least)) return new List<List<int>>();
            var slivers = new Slivers(pieces, face, least);
            slivers.JoinAll();
            return slivers.Kept();
        }

        // Pieces joined to one another until none is too small, the smallest first.
        sealed class Slivers
        {
            const int LeftOut = -1;

            readonly List<List<(MeshSlicer.Part part, int of)>> pieces;
            readonly List<Bounds> bounds;
            readonly float[] face;             // how large each group is across the axis, m2
            readonly float least;
            readonly List<int>[] groups;       // null: gone, into another or left out
            readonly int[] home;               // which group each piece is in
            readonly bool[] settled;           // large enough, or with nothing beside it to go with

            internal List<List<int>> Kept() => new(System.Array.FindAll(groups, g => g != null));

            internal Slivers(List<List<(MeshSlicer.Part part, int of)>> pieces, float[] face, float least)
            {
                this.pieces = pieces;
                this.face = face;
                this.least = least;
                bounds = pieces.ConvertAll(BoundsOf);
                groups = new List<int>[face.Length];
                home = new int[face.Length];
                settled = new bool[face.Length];
                for (int i = 0; i < face.Length; i++)
                {
                    settled[i] = face[i] >= least;
                    // (Thinner than a hair: its two sides cannot be told apart.)
                    if (!settled[i] && Thickness(pieces[i]) < Hair) { home[i] = LeftOut; continue; }
                    home[i] = i;
                    groups[i] = new List<int> { i };
                }
            }

            internal void JoinAll()
            {
                for (int small = Smallest(); small >= 0; small = Smallest())
                {
                    int to = Beside(small);
                    if (to < 0) { settled[small] = true; continue; }
                    foreach (int i in groups[small]) home[i] = to;
                    groups[to].AddRange(groups[small]);
                    groups[small] = null;
                    face[to] += face[small];
                    settled[to] |= face[to] >= least;
                }
            }

            int Smallest()
            {
                int smallest = -1;
                for (int i = 0; i < groups.Length; i++)
                    if (!settled[i] && groups[i] != null && (smallest < 0 || face[i] < face[smallest])) smallest = i;
                return smallest;
            }

            // The group it shares the most of its sides with (-1: none).
            int Beside(int small)
            {
                var shared = new SortedDictionary<int, float>();
                foreach (int i in groups[small])
                {
                    var near = bounds[i];
                    near.Expand(2e-3f);
                    for (int j = 0; j < home.Length; j++)
                    {
                        if (home[j] == LeftOut || home[j] == small || !near.Intersects(bounds[j])) continue;
                        shared.TryGetValue(home[j], out float had);
                        shared[home[j]] = had + Shared(pieces[i], pieces[j]);
                    }
                }

                int best = -1;
                float most = 0f;
                foreach (var (to, area) in shared) if (area > most) { most = area; best = to; }
                return best;
            }
        }

        // How large a closed part is seen along an axis, m2: half of what its faces add up to that way.
        static float FaceAcross(MeshSlicer.Part part, Vector3 axis)
        {
            float sum = 0f;
            foreach (var t in part.tris)
                for (int i = 0; i + 2 < t.Count; i += 3) sum += Mathf.Abs(Vector3.Dot(Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]), axis));
            return sum * 0.25f;
        }

        // How thick a piece is as if it were a plate, m.
        static float Thickness(List<(MeshSlicer.Part part, int of)> piece)
        {
            float area = 0f;
            foreach (var (part, _) in piece) area += MeshSlicer.Area(part);
            return 2f * VolumeOf(piece) / Mathf.Max(1e-12f, area);
        }

        // How much of the cut faces of one piece lies against another, m2.
        static float Shared(List<(MeshSlicer.Part part, int of)> one, List<(MeshSlicer.Part part, int of)> other)
        {
            float area = 0f;
            foreach (var (mine, of) in one)
                foreach (var (theirs, solid) in other)
                {
                    if (of != solid) continue;
                    var bounds = BoundsOf(theirs);
                    var t = mine.Inside;
                    for (int i = 0; i + 2 < t.Count; i += 3)
                    {
                        Vector3 cross = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                        if (cross.sqrMagnitude < 1e-20f) continue;
                        if (LiesAgainst(theirs, bounds, t[i], t[i + 1], t[i + 2], cross)) area += cross.magnitude * 0.5f;
                    }
                }
            return area;
        }
    }
}
