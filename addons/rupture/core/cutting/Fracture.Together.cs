// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Several solids broken as one body: the same cells cut through all of them.
    public static partial class Fracture
    {
        /// <summary>
        /// Cuts all solids of a body along the same cracks. The pattern is cut in a box round them all, where
        /// every cell comes out convex, and each solid is then clipped to each cell; what a cell holds of them
        /// is one piece.
        /// </summary>
        internal static List<CutBody.Cell> Together(CutBody body, FractureSettings settings)
        {
            using var run = CutRun.Begin(settings.of, null);
            var pieces = settings.pattern == FracturePattern.Decompose ? IslandsOf(body) : CutAlong(Cells(body, settings), body, settings, run);
            pieces = WithoutSlivers(pieces, body.bounds, settings);
            float smallest = settings.minVolume;
            pieces.RemoveAll(p => VolumeOf(p) < smallest);
            if (settings.dropInside) pieces.RemoveAll(p => p.TrueForAll(h => h.part.Outside.Count == 0));
            if (settings.dropSmallerThan > 0f) pieces.RemoveAll(p => BoundsOf(p).size.magnitude < settings.dropSmallerThan);
            if (settings.clusters > 0) pieces = Grouped(pieces, settings);
            return pieces.ConvertAll(p => ToCell(body, p));
        }

        static List<List<(MeshSlicer.Part part, int of)>> IslandsOf(CutBody body)
        {
            var pieces = new List<List<(MeshSlicer.Part, int)>>();
            for (int i = 0; i < body.solids.Count; i++)
                foreach (var island in WithCavities(MeshSlicer.Islands(body.solids[i].part))) pieces.Add(new List<(MeshSlicer.Part, int)> { (island, i) });
            return pieces;
        }

        // What each cell, by the planes round it, holds of the solids.
        static List<List<(MeshSlicer.Part part, int of)>> CutAlong(List<List<Plane>> cells, CutBody body, FractureSettings settings, CutRun run)
        {
            var pieces = new List<List<(MeshSlicer.Part, int)>>();
            foreach (var planes in cells)
            {
                var held = new List<(MeshSlicer.Part, int)>();
                for (int i = 0; i < body.solids.Count; i++)
                {
                    run.CutFrom(body.solids[i].part);
                    var part = Clip(body.solids[i].part, planes);
                    if (part != null && !part.Empty) held.Add((part, i));
                }
                if (held.Count == 0) continue;
                if (settings.separateIslands) pieces.AddRange(Apart(held));
                else pieces.Add(held);
            }
            return pieces;
        }

        /// <summary>A piece from what it has of each of a body's solids.</summary>
        internal static CutBody.Cell ToCell(CutBody body, List<(MeshSlicer.Part part, int of)> held)
        {
            // (One entry for each solid, however many islands of it there are.)
            held.Sort((a, b) => a.of.CompareTo(b.of));
            var solids = new List<CutBody.Solid>();
            var of = new List<int>();
            foreach (var (part, i) in held)
            {
                if (of.Count > 0 && of[^1] == i)
                {
                    var joined = new MeshSlicer.Part();
                    joined.Add(solids[^1].part);
                    joined.Add(part);
                    solids[^1] = new CutBody.Solid { part = joined, material = body.solids[i].material };
                    continue;
                }
                solids.Add(new CutBody.Solid { part = part, material = body.solids[i].material });
                of.Add(i);
            }
            return CutBody.Cell.From(solids, of);
        }

        // The planes round each cell of the pattern, normals pointing out.
        static List<List<Plane>> Cells(CutBody body, FractureSettings settings)
        {
            var s = settings.Clone();
            s.separateIslands = false; s.dropInside = false; s.dropSmallerThan = 0f; s.clusters = 0; s.minVolume = 0f; s.joinBelow = 0f;
            if (s.pattern == FracturePattern.Thickness)
            {
                // Sized by the solids themselves, not by the box round them.
                var all = new MeshSlicer.Part();
                foreach (var solid in body.solids) all.Add(solid.part);
                s.points = ThicknessSeeds(all, body.bounds, s, new System.Random(s.seed));
                s.pattern = FracturePattern.Custom;
                s.clusterAmount = 0;
            }
            var box = MeshSlicer.Box(body.bounds.center, body.bounds.size * 1.02f + Vector3.one * (0.01f * body.bounds.size.magnitude));
            var cells = s.onlyInside is Bounds region ? Inside(box, region, s) : RunOne(box, body.bounds, s);
            return cells.ConvertAll(PlanesOf);
        }

        static List<Plane> PlanesOf(MeshSlicer.Part cell)
        {
            var planes = new List<Plane>();
            var t = cell.Inside;
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                if (n.sqrMagnitude < 1e-18f) continue;
                var plane = new Plane(n.normalized, t[i]);
                if (!planes.Exists(p => Vector3.Dot(p.normal, plane.normal) > 0.9999f && Mathf.Abs(p.distance - plane.distance) < 1e-4f)) planes.Add(plane);
            }
            return planes;
        }

        // What of a part lies inside a cell. Null: nothing.
        static MeshSlicer.Part Clip(MeshSlicer.Part part, List<Plane> planes)
        {
            foreach (var plane in planes) if (!Keep(ref part, plane)) return null;
            return part;
        }

        /// <summary>
        /// What a cell or a cut leaves, in bits that hang together: islands whose boxes meet stay together, for
        /// the solids of one body touch without sharing a corner.
        /// </summary>
        internal static List<List<(MeshSlicer.Part part, int of)>> Apart(List<(MeshSlicer.Part part, int of)> held)
        {
            var islands = new List<(MeshSlicer.Part part, int of)>();
            foreach (var (part, of) in held)
                foreach (var island in WithCavities(MeshSlicer.Islands(part))) islands.Add((island, of));
            if (islands.Count < 2) return new List<List<(MeshSlicer.Part, int)>> { islands };
            var boxes = islands.ConvertAll(i =>
            {
                var b = BoundsOf(i.part);
                b.Expand(2e-4f + b.size.magnitude * 0.01f);
                return b;
            });
            var groups = new List<List<(MeshSlicer.Part, int)>>();
            var taken = new bool[islands.Count];
            for (int i = 0; i < islands.Count; i++)
            {
                if (taken[i]) continue;
                taken[i] = true;
                var members = new List<int> { i };
                for (int k = 0; k < members.Count; k++)
                    for (int j = 0; j < islands.Count; j++)
                        if (!taken[j] && boxes[members[k]].Intersects(boxes[j])) { taken[j] = true; members.Add(j); }
                groups.Add(members.ConvertAll(m => islands[m]));
            }
            return groups;
        }

        static float VolumeOf(List<(MeshSlicer.Part part, int of)> piece)
        {
            float v = 0f;
            foreach (var (part, _) in piece) v += MeshSlicer.Volume(part);
            return v;
        }

        static Bounds BoundsOf(List<(MeshSlicer.Part part, int of)> piece)
        {
            var b = BoundsOf(piece[0].part);
            foreach (var (part, _) in piece) b.Encapsulate(BoundsOf(part));
            return b;
        }

        // Pieces joined into larger chunks: each solid's share of a chunk is one solid again.
        static List<List<(MeshSlicer.Part part, int of)>> Grouped(List<List<(MeshSlicer.Part part, int of)>> pieces, FractureSettings s)
        {
            if (pieces.Count <= s.clusters) return pieces;
            return ClusterGroups(pieces.ConvertAll(p => BoundsOf(p).center), s.clusters, s.seed).ConvertAll(group => Merged(pieces, group));
        }

        // Some of the pieces as one.
        static List<(MeshSlicer.Part part, int of)> Merged(List<List<(MeshSlicer.Part part, int of)>> pieces, List<int> group)
        {
            if (group.Count == 1) return pieces[group[0]];
            var bySolid = new SortedDictionary<int, List<MeshSlicer.Part>>();
            foreach (int i in group)
                foreach (var (part, of) in pieces[i])
                {
                    if (!bySolid.TryGetValue(of, out var parts)) bySolid[of] = parts = new List<MeshSlicer.Part>();
                    parts.Add(part);
                }
            var chunk = new List<(MeshSlicer.Part, int)>();
            foreach (var (of, parts) in bySolid) chunk.Add((Join(parts), of));
            return chunk;
        }
    }
}
