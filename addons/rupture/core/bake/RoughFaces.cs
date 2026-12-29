// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Breaks up the cut faces of a piece: they are divided into small triangles and their corners pushed about by
    /// a noise that depends only on where they are, so the same face comes out the same on both pieces it belongs
    /// to. Corners on the outer surface stay where they are.
    /// </summary>
    static class RoughFaces
    {
        const int MostPasses = 3;

        /// <summary>A piece with its cut faces broken up.</summary>
        /// <param name="part">The piece as it was cut.</param>
        /// <param name="amplitude">How far a corner is pushed at most, m.</param>
        /// <param name="grain">The size of the bumps, m.</param>
        /// <param name="coarser">How many times larger the triangles are than such bumps ask for: a coarser likeness of the same face.</param>
        /// <returns>A new piece.</returns>
        internal static MeshSlicer.Part Of(MeshSlicer.Part part, float amplitude, float grain, float coarser = 1f)
        {
            var outer = part.Outside;
            var result = new MeshSlicer.Part();
            result.Outside.AddRange(outer);
            float f = 1f / Mathf.Max(0.02f, grain);
            foreach (var p in Divided(part.Inside, grain * 1.5f * coarser))
            {
                if (OnSurface(outer, p)) { result.Inside.Add(p); continue; }
                Vector3 push = new(
                    Mathf.PerlinNoise(p.y * f + 11.3f, p.z * f + 7.1f) - 0.5f,
                    Mathf.PerlinNoise(p.z * f + 3.7f, p.x * f + 19.9f) - 0.5f,
                    Mathf.PerlinNoise(p.x * f + 5.3f, p.y * f + 13.1f) - 0.5f);
                result.Inside.Add(p + push * (2f * amplitude));
            }
            return result;
        }

        // Each triangle in four until none has a side longer than this, or it has been done often enough.
        static List<Vector3> Divided(List<Vector3> triangles, float longest)
        {
            var now = new List<Vector3>(triangles);
            for (int pass = 0; pass < MostPasses; pass++)
            {
                var next = new List<Vector3>(now.Count * 2);
                bool split = false;
                for (int i = 0; i < now.Count; i += 3)
                {
                    Vector3 a = now[i], b = now[i + 1], c = now[i + 2];
                    if (Mathf.Max((b - a).magnitude, Mathf.Max((c - b).magnitude, (a - c).magnitude)) <= longest) { next.Add(a); next.Add(b); next.Add(c); continue; }
                    Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;
                    next.Add(a); next.Add(ab); next.Add(ca);
                    next.Add(ab); next.Add(b); next.Add(bc);
                    next.Add(ca); next.Add(bc); next.Add(c);
                    next.Add(ab); next.Add(bc); next.Add(ca);
                    split = true;
                }
                now = next;
                if (!split) break;
            }
            return now;
        }

        // Whether a point lies on one of the triangles, with a little slack.
        static bool OnSurface(List<Vector3> tris, Vector3 p)
        {
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
                Vector3 n = Vector3.Cross(b - a, c - a);
                float len = n.magnitude;
                if (len < 1e-10f) continue;
                n /= len;
                if (Mathf.Abs(Vector3.Dot(n, p - a)) > 2e-3f) continue;
                float slack = -2e-3f * Mathf.Sqrt(len);
                if (Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= slack
                    && Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= slack
                    && Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= slack) return true;
            }
            return false;
        }
    }
}
