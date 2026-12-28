// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        /// <summary>
        /// Seeds for the Thickness pattern: points inside the part, picked more often where it is thin, so a
        /// cell's size follows the local thickness (a piece's volume goes as the cube of it). The part must be
        /// closed with its faces turned outwards.
        /// </summary>
        /// <param name="part">The closed part to cut.</param>
        /// <param name="b">Its bounds.</param>
        /// <param name="s">The settings: amount, thinBias, centre and focusStrength.</param>
        /// <param name="rng">The random source.</param>
        /// <returns>About <c>s.pieces</c> seeds inside the part.</returns>
        public static List<Vector3> ThicknessSeeds(MeshSlicer.Part part, Bounds b, FractureSettings s, System.Random rng)
        {
            var tris = new List<Vector3>(part.Outside);
            tris.AddRange(part.Inside);
            int wanted = Mathf.Max(2, s.pieces);
            FindCandidates(tris, b, s, wanted, rng, out var points, out var weights);
            return points.Count <= wanted ? points : PickByWeight(points, weights, wanted, rng);
        }

        // Candidates: a point of the surface (picked by area), then a random way in along the inward
        // normal, short of the far side. Thin places have much surface for their volume, so they get
        // candidates in plenty; the weight then sets how the pieces' size follows the thickness: a
        // density of 1 / thickness^3 for thinBias 1, an even one for 0.
        static void FindCandidates(List<Vector3> tris, Bounds b, FractureSettings s, int wanted, System.Random rng, out List<Vector3> points, out List<float> weights)
        {
            points = new List<Vector3>();
            weights = new List<float>();
            var areas = AreasUpTo(tris, out float area);
            int target = Mathf.Clamp(wanted * 12, 200, 8000);
            float exponent = 3f * Mathf.Clamp01(s.thinBias);
            float r2 = Mathf.Pow(Mathf.Max(1e-3f, s.focusSize * b.size.magnitude * 0.5f), 2f);
            for (int tries = 0; points.Count < target && tries < target * 4 && area > 0f; tries++)
            {
                int t = System.Array.BinarySearch(areas, (float)rng.NextDouble() * area);
                if (t < 0) t = ~t;
                var on = PointOn(tris, 3 * Mathf.Min(t, areas.Length - 1), rng, out var inward);
                float through = Nearest(tris, on + inward * 1e-4f, inward);
                if (float.IsInfinity(through) || through < 1e-4f) continue;
                var p = on + inward * (through * (0.1f + 0.8f * (float)rng.NextDouble()));
                float thick = Mathf.Max(1e-3f, through);   // how thick the solid is across, here
                float w = Mathf.Pow(thick, 1f - exponent);
                if (s.focusStrength > 0f) w *= 1f + 150f * s.focusStrength * s.focusStrength * Mathf.Exp(-(p - s.focus).sqrMagnitude / r2);
                points.Add(p);
                weights.Add(w);
            }
        }

        // Of each triangle, the area of all up to and with it.
        static float[] AreasUpTo(List<Vector3> tris, out float area)
        {
            var areas = new float[tris.Count / 3];
            area = 0f;
            for (int i = 0; i < areas.Length; i++)
            {
                area += Vector3.Cross(tris[3 * i + 1] - tris[3 * i], tris[3 * i + 2] - tris[3 * i]).magnitude * 0.5f;
                areas[i] = area;
            }

            return areas;
        }

        // A point anywhere on a triangle, and which way is in from there.
        static Vector3 PointOn(List<Vector3> tris, int first, System.Random rng, out Vector3 inward)
        {
            Vector3 a = tris[first], b = tris[first + 1], c = tris[first + 2];
            inward = -Vector3.Cross(b - a, c - a).normalized;
            float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            return a + (b - a) * u + (c - a) * v;
        }

        // As many of the points as are wanted, none twice, each the likelier the more it weighs.
        static List<Vector3> PickByWeight(List<Vector3> points, List<float> weights, int wanted, System.Random rng)
        {
            float total = 0f;
            foreach (var w in weights) total += w;
            var picked = new List<Vector3>(wanted);
            for (int k = 0; k < wanted && total > 0f; k++)
            {
                float x = (float)rng.NextDouble() * total;
                int i = 0;
                for (; i < weights.Count - 1; i++) { x -= weights[i]; if (x <= 0f) break; }
                picked.Add(points[i]);
                total -= weights[i];
                weights[i] = 0f;
            }

            return picked;
        }

        // How far a ray goes before it meets the surface (infinity if it never does). Möller–Trumbore.
        static float Nearest(List<Vector3> tris, Vector3 o, Vector3 d)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                Vector3 a = tris[i], e1 = tris[i + 1] - a, e2 = tris[i + 2] - a, h = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, h);
                if (Mathf.Abs(det) < 1e-12f) continue;
                float inv = 1f / det;
                Vector3 sv = o - a;
                float u = Vector3.Dot(sv, h) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(sv, e1);
                float v = Vector3.Dot(d, q) * inv;
                if (v < 0f || u + v > 1f) continue;
                float t = Vector3.Dot(e2, q) * inv;
                if (t > 0f && t < best) best = t;
            }
            return best;
        }
    }
}
