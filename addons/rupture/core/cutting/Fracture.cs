// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Rupture's fracturing, used when a building is baked: cells cut from a closed piece with
    /// <see cref="MeshSlicer"/>, so every fragment is a closed solid with capped inside faces. The cell
    /// space is stretched by pattern: timber splits into long splinters along its grain, masonry into
    /// flat courses or along its mortar joints, concrete into blocky chunks, glass into rings and rays.
    /// </summary>
    public static partial class Fracture
    {
        // One island's fracture (see Run).
        static List<MeshSlicer.Part> RunOne(MeshSlicer.Part part, Bounds b, FractureSettings s)
        {
            var rng = new System.Random(s.seed);
            switch (s.pattern)
            {
                // (Cut where that was asked for: nothing is knocked out of these.)
                case FracturePattern.Slice: return Layers(part, b, s, rng);
                case FracturePattern.Slices: return Sliced(part, s.slices, s.minVolume);
                case FracturePattern.Custom when s.points is { Count: > 0 }: return Voronoi(part, CustomSeeds(b, s, rng), Vector3.one, minVolume: s.minVolume);
            }

            var pieces = s.pattern switch
            {
                FracturePattern.Bricks => Bricks(part, s.bricks ? s.bricks : PlainBond, s.patternFrame, s.minVolume,
                    s.patternFrame.MultiplyPoint3x4(s.focus), s.brickFineRadius, s.brickCoarseStep, s.brickSplit, s.seed),
                FracturePattern.Tets => Tets(part, b, s.pieces, rng, s.minVolume),
                FracturePattern.Radial => Web(part, b, s, rng),
                FracturePattern.Voxels => Grid(part, b, s),
                // (Crumbs stay for now: they are joined to what they lie against, or left out then.)
                FracturePattern.Hexagon => Voronoi(part, HexSeeds(b, s, rng), Stretch3(s.AxisVector), minVolume: s.joinBelow > 0f ? 0f : s.minVolume),
                FracturePattern.Thickness => Voronoi(part, ThicknessSeeds(part, b, s, rng), Vector3.one, minVolume: s.minVolume),
                _ => Voronoi(part, ScatteredSeeds(b, s, rng), StretchFor(s), minVolume: s.minVolume),
            };
            return Cull(pieces, s, rng);
        }

        // Points all over the bounds, as many as asked crowded round the centre.
        static List<Vector3> ScatteredSeeds(Bounds b, FractureSettings s, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var seeds = new List<Vector3>();
            Vector3 centre = b.ClosestPoint(s.focus);
            int near = Mathf.RoundToInt(s.pieces * s.focusStrength);
            float radius = s.focusSize * b.size.magnitude * 0.5f;
            for (int i = 0; i < near; i++)
                seeds.Add(b.ClosestPoint(centre + Random3(rng) * (radius * R())));
            for (int i = near; i < s.pieces; i++)
                seeds.Add(new Vector3(b.min.x + R() * b.size.x, b.min.y + R() * b.size.y, b.min.z + R() * b.size.z));
            if (s.unevenness <= 0) return seeds;
            // Point clusters: a few points round some of the seeds, so cell sizes vary a lot and the
            // cells read as broken material rather than an even foam.
            float spacing = Mathf.Pow(Mathf.Max(1e-6f, b.size.x * b.size.y * b.size.z) / Mathf.Max(1, s.pieces), 1f / 3f);
            int parents = seeds.Count;
            for (int i = 0; i < parents; i++)
            {
                if (R() > 0.5f) continue;
                for (int k = 0; k < s.unevenness; k++)
                    seeds.Add(b.ClosestPoint(seeds[i] + Random3(rng) * (spacing * s.unevennessSpread * (0.4f + R()))));
            }
            return seeds;
        }

        // How the space is stretched that the cells are measured in: along the axis they grow long, or flat across it.
        static Vector3 StretchFor(FractureSettings s) => s.pattern switch
        {
            FracturePattern.Splinters => Stretch(s.AxisVector, s.strength),
            FracturePattern.Slabs => Stretch(s.AxisVector, 1f / Mathf.Max(0.05f, s.strength)),
            _ => Vector3.one,
        };

        static Vector3 Stretch(Vector3 axis, float along)
        {
            // Scale space so distances along the axis count for less: cells grow long in that direction.
            Vector3 a = Geometry.Abs(axis);
            return new Vector3(Mathf.Lerp(1f, along, a.x), Mathf.Lerp(1f, along, a.y), Mathf.Lerp(1f, along, a.z));
        }

        /// <summary>Damage culling: leave out the fragments inside a ragged sphere round the centre.</summary>
        static List<MeshSlicer.Part> Cull(List<MeshSlicer.Part> parts, FractureSettings s, System.Random rng)
        {
            if (s.cullRadius <= 0f) return parts;
            Vector3 c = s.focus;
            var kept = new List<MeshSlicer.Part>();
            foreach (var p in parts)
            {
                float r = s.cullRadius * (1f - s.cullNoise + s.cullNoise * 2f * (float)rng.NextDouble());
                if ((MeshSlicer.Centroid(p) - c).sqrMagnitude > r * r) kept.Add(p);
            }
            return kept;
        }

        static void Range(MeshSlicer.Part part, Plane plane, out float lo, out float hi)
        {
            lo = float.MaxValue; hi = float.MinValue;
            foreach (var t in part.tris)
                foreach (var v in t)
                {
                    float d = plane.GetDistanceToPoint(v);
                    if (d < lo) lo = d;
                    if (d > hi) hi = d;
                }
        }

        static Vector3 Random3(System.Random rng)
        {
            Vector3 v;
            do v = new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);
            while (v.sqrMagnitude > 1f || v.sqrMagnitude < 1e-6f);
            return v;
        }
    }
}
