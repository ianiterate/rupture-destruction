// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        /// <summary>
        /// Run a fracture pattern on a closed part (its local space; bounds are the part's bounds).
        /// Every fragment is a closed solid with capped inside faces. With
        /// <see cref="FractureSettings.separateIslands"/>, each island of the part is fractured on its own,
        /// its share of the pieces going by its volume, and what a cell holds on both sides of a gap comes out
        /// as pieces of their own.
        /// </summary>
        /// <param name="part">The closed part to cut.</param>
        /// <param name="b">Its bounds.</param>
        /// <param name="s">The pattern and its settings.</param>
        /// <returns>Every piece as a closed solid.</returns>
        public static List<MeshSlicer.Part> Run(MeshSlicer.Part part, Bounds b, FractureSettings s)
        {
            using var run = CutRun.Begin(s.of, part);
            var pieces = s.pattern == FracturePattern.Decompose ? WithCavities(MeshSlicer.Islands(part)) : RunIslands(part, b, s);
            // A mesh with a second material keeps it in the list the cut faces use, so inner pieces cannot be told there.
            if (s.dropInside && part.Inside.Count == 0 && pieces.Exists(p => p.Outside.Count > 0)) pieces.RemoveAll(p => p.Outside.Count == 0);
            if (s.dropSmallerThan > 0f) pieces.RemoveAll(p => BoundsOf(p).size.magnitude < s.dropSmallerThan);
            return s.clusters > 0 ? Clusters(pieces, s.clusters, s.seed) : pieces;
        }

        static List<MeshSlicer.Part> RunIslands(MeshSlicer.Part part, Bounds b, FractureSettings s)
        {
            if (!s.separateIslands) return WithoutSlivers(RunOne(part, b, s), b, s);
            var islands = WithCavities(MeshSlicer.Islands(part));
            if (islands.Count == 1) return WithoutSlivers(Parted(RunOne(part, b, s), s.minVolume), b, s);
            float total = 0f;
            var volumes = new float[islands.Count];
            for (int i = 0; i < islands.Count; i++)
            {
                volumes[i] = Mathf.Abs(MeshSlicer.Volume(islands[i]));
                total += volumes[i];
            }
            float small = s.islandSize * b.size.magnitude;
            var pieces = new List<MeshSlicer.Part>();
            var kept = new MeshSlicer.Part();
            for (int i = 0; i < islands.Count; i++)
            {
                var e = islands[i];
                var eb = BoundsOf(e);
                if (eb.size.magnitude < small)
                {
                    if (!s.combineIslands) { pieces.Add(e); continue; }
                    kept.Add(e);
                    continue;
                }
                pieces.AddRange(CutIsland(e, eb, s, Mathf.Max(1, Mathf.RoundToInt(s.pieces * volumes[i] / Mathf.Max(1e-9f, total)))));
            }
            if (!kept.Empty) pieces.Add(kept);
            return pieces;
        }

        // One island cut by the pattern into its share of the pieces.
        static List<MeshSlicer.Part> CutIsland(MeshSlicer.Part island, Bounds b, FractureSettings s, int share)
        {
            var one = s.Clone();
            one.pieces = share;
            if (one.points != null) one.points = one.points.FindAll(b.Contains);
            return StaysWhole(one) ? new List<MeshSlicer.Part> { island } : WithoutSlivers(Parted(RunOne(island, b, one), s.minVolume), b, one);
        }

        // An island too small for a piece of its own, or for Custom one with no point in it. (Slices, webs and cells of a set size cut whatever they cross.)
        static bool StaysWhole(FractureSettings s)
        {
            if (s.pattern == FracturePattern.Custom) return s.points == null || s.points.Count == 0;
            bool placed = s.pattern == FracturePattern.Slices || s.pattern == FracturePattern.Radial || (s.pattern == FracturePattern.Hexagon && s.cellSize > 0f);
            return s.pieces == 1 && !placed;
        }

        // A cell that reaches over a gap holds bits that do not touch (the ends of a U's arms): each is a piece. They
        // are told apart by their surfaces and not by the boxes round them, so a bit in the hollow of another is one too.
        static List<MeshSlicer.Part> Parted(List<MeshSlicer.Part> pieces, float minVolume)
        {
            var parted = new List<MeshSlicer.Part>(pieces.Count);
            foreach (var piece in pieces)
            {
                var bits = WithCavities(MeshSlicer.Islands(piece));
                if (bits.Count > 1) bits.RemoveAll(bit => MeshSlicer.Volume(bit) < minVolume);
                parted.AddRange(bits);
            }
            return parted;
        }

        // A hollow's inner surface faces in and is no solid of its own: it stays with the island round it.
        static List<MeshSlicer.Part> WithCavities(List<MeshSlicer.Part> islands)
        {
            if (islands.Count < 2) return islands;
            var solids = new List<MeshSlicer.Part>();
            var cavities = new List<MeshSlicer.Part>();
            foreach (var e in islands)
            {
                if (SignedVolume(e) < 0f) cavities.Add(e);
                else solids.Add(e);
            }
            if (cavities.Count == 0 || solids.Count == 0) return islands;
            var bounds = solids.ConvertAll(BoundsOf);
            foreach (var c in cavities)
            {
                var cb = BoundsOf(c);
                int host = SmallestRound(cb, bounds);
                if (host < 0) { solids.Add(c); bounds.Add(cb); continue; }
                var joined = new MeshSlicer.Part();
                joined.Add(solids[host]);
                joined.Add(c);
                solids[host] = joined;
            }
            return solids;
        }

        // The smallest box that a box lies in, or -1.
        static int SmallestRound(Bounds inner, List<Bounds> boxes)
        {
            int found = -1;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!boxes[i].Contains(inner.min) || !boxes[i].Contains(inner.max)) continue;
                if (found < 0 || boxes[i].size.sqrMagnitude < boxes[found].size.sqrMagnitude) found = i;
            }
            return found;
        }

        internal static float SignedVolume(MeshSlicer.Part p)
        {
            float v = 0f;
            foreach (var t in p.tris)
                for (int i = 0; i + 2 < t.Count; i += 3) v += Vector3.Dot(t[i], Vector3.Cross(t[i + 1], t[i + 2]));
            return v / 6f;
        }

        internal static Bounds BoundsOf(MeshSlicer.Part p)
        {
            var b = new Bounds(p.Outside.Count > 0 ? p.Outside[0] : p.Inside.Count > 0 ? p.Inside[0] : Vector3.zero, Vector3.zero);
            for (int t = 0; t < 2; t++) foreach (var v in p.tris[t]) b.Encapsulate(v);
            return b;
        }
    }
}
