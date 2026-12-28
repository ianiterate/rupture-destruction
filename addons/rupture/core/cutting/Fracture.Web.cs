// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        /// <summary>
        /// The Radial pattern: a spider's web round the centre, as glass breaks. Cracks run straight out from
        /// the centre, and arcs cross them in rings, close together near the centre and wide apart further
        /// out, so the pieces are small round the point struck and long narrow shards towards the edges. The
        /// cracks run right through along the axis.
        /// </summary>
        /// <param name="part">The closed part to cut.</param>
        /// <param name="b">Its bounds.</param>
        /// <param name="s">The settings: axis, centre, rings and rays, how far the rings reach and how they are spread.</param>
        /// <param name="rng">The random source.</param>
        /// <returns>Every piece as a closed solid.</returns>
        public static List<MeshSlicer.Part> Web(MeshSlicer.Part part, Bounds b, FractureSettings s, System.Random rng)
        {
            using var run = CutRun.Begin(s.of, part);
            float R() => (float)rng.NextDouble();
            Vector3 ax = s.AxisVector.normalized;
            var (u, v) = Geometry.Sideways(ax);
            Vector3 centre = b.ClosestPoint(s.focus);
            int rays = Mathf.Max(3, s.rays);
            // The rays: even round the centre, each nudged so no two sectors are alike.
            var angles = new float[rays];
            for (int k = 0; k < rays; k++) angles[k] = Mathf.Repeat((k + (R() - 0.5f) * 1.6f * s.randomRays) / rays, 1f) * Mathf.PI * 2f;
            System.Array.Sort(angles);
            angles = NoWideSectors(angles);
            rays = angles.Length;
            float far = b.size.magnitude;
            var pieces = new List<MeshSlicer.Part>();
            for (int k = 0; k < rays; k++)
            {
                float a0 = angles[k], a1 = k + 1 < rays ? angles[k + 1] : angles[0] + Mathf.PI * 2f;
                Vector3 d0 = Mathf.Cos(a0) * u + Mathf.Sin(a0) * v, d1 = Mathf.Cos(a1) * u + Mathf.Sin(a1) * v;
                // The sector between two rays: in front of the first, behind the second.
                var wedge = part;
                if (!Keep(ref wedge, new Plane(Vector3.Cross(d0, ax), centre)) || !Keep(ref wedge, new Plane(Vector3.Cross(ax, d1), centre))) continue;
                float half = (a1 - a0) * 0.5f, mid = a0 + half;
                pieces.AddRange(CutByRings(wedge, centre, Mathf.Cos(mid) * u + Mathf.Sin(mid) * v, half, far * 0.5f * s.webRadius, s, rng));
            }
            pieces.RemoveAll(p => p == null || MeshSlicer.Volume(p) < s.minVolume);
            return pieces;
        }

        // Rings across a sector: chords, each sector's own, tighter near the centre. (outward: along its middle. half: of the angle it takes up.)
        static List<MeshSlicer.Part> CutByRings(MeshSlicer.Part wedge, Vector3 centre, Vector3 outward, float half, float reach, FractureSettings s, System.Random rng)
        {
            var bands = new List<MeshSlicer.Part>();
            int rings = Mathf.Max(1, s.rings);
            float last = Vector3.Dot(centre, outward);
            for (int r = 1; r <= rings; r++)
            {
                float step = Mathf.Clamp01((r - 0.5f + ((float)rng.NextDouble() - 0.5f) * 1.2f * s.randomRings + 0.5f * (1f - s.randomRings)) / rings);
                float radius = reach * Mathf.Pow(step, 1f + 2f * s.ringFocus);
                float at = Vector3.Dot(centre, outward) + radius * Mathf.Cos(half);
                if (at <= last + 1e-3f) continue;
                last = at;
                var chord = new Plane(outward, -at);   // points out: below is the inner band
                if (!MeshSlicer.Slice(wedge, chord, out var outer, out var inner)) continue;
                bands.Add(inner);
                wedge = outer;
            }
            bands.Add(wedge);
            return bands;
        }

        // A sector is cut as what lies between two planes, which only holds under half a turn: wider ones are halved.
        static float[] NoWideSectors(float[] angles)
        {
            var result = new List<float>(angles.Length + 2);
            for (int k = 0; k < angles.Length; k++)
            {
                float a0 = angles[k], a1 = k + 1 < angles.Length ? angles[k + 1] : angles[0] + Mathf.PI * 2f;
                result.Add(a0);
                if (a1 - a0 > Mathf.PI * 0.9f) result.Add((a0 + a1) * 0.5f);
            }
            return result.ToArray();
        }

        // The Custom pattern's seeds: each point, and as many more as asked crowded round it.
        static List<Vector3> CustomSeeds(Bounds b, FractureSettings s, System.Random rng)
        {
            var seeds = new List<Vector3>(s.points);
            // Kept inside a thin object's thickness, so a pane's small pieces run through it, not in layers.
            float r = Mathf.Max(1e-4f, s.clusterRadius);
            var flat = new Vector3(Mathf.Min(1f, b.extents.x * 0.5f / r), Mathf.Min(1f, b.extents.y * 0.5f / r), Mathf.Min(1f, b.extents.z * 0.5f / r));
            foreach (var p in s.points)
                for (int i = 0; i < s.clusterAmount; i++)
                    seeds.Add(b.ClosestPoint(p + Vector3.Scale(Random3(rng), flat) * (r * Mathf.Pow((float)rng.NextDouble(), 0.7f))));
            return seeds;
        }

        // Keeps the part below the plane; false when nothing of it is left.
        static bool Keep(ref MeshSlicer.Part part, Plane plane)
        {
            Range(part, plane, out float lo, out float hi);
            if (hi <= 1e-5f) return true;
            if (lo >= -1e-5f) { part = null; return false; }
            return SliceRobust(ref part, plane) || part != null;
        }
    }
}
