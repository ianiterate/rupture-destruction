// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        /// <summary>
        /// Which fragments touch: pairs that share a cut face (an inside face of one lying on an inside face of
        /// the other, facing the other way). Area is what the two faces really have in common, and the centroid
        /// is that common part's: fragments that meet only along an edge or at a corner do not touch, and two
        /// that overlap by half are joined by half a face.
        /// </summary>
        public static List<(int a, int b, float area, Vector3 centroid)> Links(List<MeshSlicer.Part> parts)
            => Faces(parts).ConvertAll(f => (f.a, f.b, f.area, f.centroid));

        // The same with the way each shared face looks: out of a, into b.
        internal static List<(int a, int b, float area, Vector3 centroid, Vector3 normal)> Faces(List<MeshSlicer.Part> parts)
        {
            var planes = parts.ConvertAll(ByPlane);
            var bounds = parts.ConvertAll(BoundsOf);
            var links = new List<(int, int, float, Vector3, Vector3)>();
            List<Vector2> clip = new(), spare = new();
            for (int i = 0; i < parts.Count; i++)
                for (int j = i + 1; j < parts.Count; j++)
                {
                    var bi = bounds[i]; bi.Expand(0.002f);
                    if (bi.Intersects(bounds[j]) && Share(planes[i], planes[j], clip, spare, out float area, out Vector3 centroid, out Vector3 normal))
                        links.Add((i, j, area, centroid, normal));
                }
            return links;
        }

        // A part's cut faces by the plane they lie in, each as a list of triangles.
        static Dictionary<(int, int, int, int), List<Vector3>> ByPlane(MeshSlicer.Part part)
        {
            var planes = new Dictionary<(int, int, int, int), List<Vector3>>();
            var t = part.Inside;
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                float area = n.magnitude * 0.5f;
                if (area < 1e-7f) continue;
                n /= area * 2f;
                var key = PlaneKey(n, Vector3.Dot(n, t[i]));
                if (!planes.TryGetValue(key, out var face)) planes[key] = face = new List<Vector3>();
                face.Add(t[i]); face.Add(t[i + 1]); face.Add(t[i + 2]);
            }
            return planes;
        }

        // What the first plane they both have a face in has of both. False: next to nothing.
        static bool Share(Dictionary<(int, int, int, int), List<Vector3>> one, Dictionary<(int, int, int, int), List<Vector3>> other,
            List<Vector2> clip, List<Vector2> spare, out float area, out Vector3 centroid, out Vector3 normal)
        {
            foreach (var (key, face) in one)
            {
                var (nx, ny, nz, dd) = key;
                if (!other.TryGetValue((-nx, -ny, -nz, -dd), out var against)) continue;
                area = Common(face, against, clip, spare, out centroid, out normal);
                return area > 1e-5f;
            }
            area = 0f;
            centroid = normal = Vector3.zero;
            return false;
        }

        // What two faces on one plane have in common: its area, its centroid and the way the first looks. Each face is a list of triangles;
        // every triangle of one is clipped to every triangle of the other.
        static float Common(List<Vector3> a, List<Vector3> b, List<Vector2> clipA, List<Vector2> clipB, out Vector3 centroid, out Vector3 normal)
        {
            Vector3 o = a[0];
            Vector3 n = Vector3.Cross(a[1] - a[0], a[2] - a[0]).normalized;
            normal = n;
            var (u, v) = Geometry.Sideways(n);
            float total = 0f; Vector2 sum = Vector2.zero;
            for (int i = 0; i < a.Count; i += 3)
                for (int j = 0; j < b.Count; j += 3)
                {
                    clipA.Clear();
                    for (int k = 0; k < 3; k++) clipA.Add(new Vector2(Vector3.Dot(a[i + k] - o, u), Vector3.Dot(a[i + k] - o, v)));
                    var b0 = new Vector2(Vector3.Dot(b[j] - o, u), Vector3.Dot(b[j] - o, v));
                    var b1 = new Vector2(Vector3.Dot(b[j + 1] - o, u), Vector3.Dot(b[j + 1] - o, v));
                    var b2 = new Vector2(Vector3.Dot(b[j + 2] - o, u), Vector3.Dot(b[j + 2] - o, v));
                    // The other face looks the other way, so its triangles wind the other way: clip inside either.
                    float wind = Mathf.Sign((b1.x - b0.x) * (b2.y - b0.y) - (b1.y - b0.y) * (b2.x - b0.x));
                    if (!Clip(clipA, clipB, b0, b1, wind) || !Clip(clipA, clipB, b1, b2, wind) || !Clip(clipA, clipB, b2, b0, wind)) continue;
                    // Area and centroid of what is left, as a fan.
                    for (int k = 1; k + 1 < clipA.Count; k++)
                    {
                        float part = Mathf.Abs((clipA[k].x - clipA[0].x) * (clipA[k + 1].y - clipA[0].y) - (clipA[k].y - clipA[0].y) * (clipA[k + 1].x - clipA[0].x)) * 0.5f;
                        total += part;
                        sum += (clipA[0] + clipA[k] + clipA[k + 1]) / 3f * part;
                    }
                }
            centroid = total > 0f ? o + u * (sum.x / total) + v * (sum.y / total) : o;
            return total;
        }

        // Keeps the part of clipA on the inner side of the edge from p to q (Sutherland and Hodgman). False when nothing is left.
        static bool Clip(List<Vector2> clipA, List<Vector2> clipB, Vector2 p, Vector2 q, float wind)
        {
            clipB.Clear();
            Vector2 e = q - p;
            for (int k = 0; k < clipA.Count; k++)
            {
                Vector2 c = clipA[k], d = clipA[(k + 1) % clipA.Count];
                float sc = (e.x * (c.y - p.y) - e.y * (c.x - p.x)) * wind, sd = (e.x * (d.y - p.y) - e.y * (d.x - p.x)) * wind;
                if (sc >= 0f) clipB.Add(c);
                if ((sc > 0f && sd < 0f) || (sc < 0f && sd > 0f)) clipB.Add(c + (d - c) * (sc / (sc - sd)));
            }
            clipA.Clear(); clipA.AddRange(clipB);
            return clipA.Count >= 3;
        }
    }
}
