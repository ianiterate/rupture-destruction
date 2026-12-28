// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        /// <summary>A closed solid as a triangle soup: outer-surface triangles and inside (cut) triangles.</summary>
        public partial class Part
        {
            /// <summary>Triangle corners, three per triangle: [0] the outer surface, [1] the inside faces.</summary>
#pragma warning disable S3887 // whoever makes a part fills its lists: that is what it is for
            public readonly List<Vector3>[] tris;
#pragma warning restore S3887

            /// <summary>The triangles of its outer surface: the first list of <see cref="tris"/>.</summary>
            public List<Vector3> Outside => tris[0];

            /// <summary>The triangles of its inside faces, those a cut has made: the second list of <see cref="tris"/>.</summary>
            public List<Vector3> Inside => tris[1];

            /// <summary>Initializes a new instance of the <see cref="Part"/> class, with nothing in it.</summary>
            public Part() : this(2) { }

            // (With a third list, while a shape is cut out of it: the faces that made, told apart from the inside faces it had.)
            internal Part(int lists)
            {
                tris = new List<Vector3>[lists];
                for (int s = 0; s < lists; s++) tris[s] = new List<Vector3>();
            }

            /// <summary>Takes in the triangles of another part as well.</summary>
            /// <param name="other">The other part, which stays as it is.</param>
            internal void Add(Part other)
            {
                Outside.AddRange(other.Outside);
                Inside.AddRange(other.Inside);
            }

            /// <summary>Whether it has no triangles at all.</summary>
            public bool Empty => System.Array.TrueForAll(tris, t => t.Count == 0);

            // Known to be one island (see Islands): set only by the slicer, for a part nothing changes afterwards.
            internal bool oneIsland;

            /// <summary>Everything a mesh needs, built off the main thread (only Mesh objects need it).</summary>
            public partial class Arrays
            {
                /// <summary>Vertex data, and the corners of the part's convex hull.</summary>
                public Vector3[] vertices, normals, hull;
                /// <summary>Vertex tangents.</summary>
                public Vector4[] tangents;
                /// <summary>Vertex UVs.</summary>
                public Vector2[] uvs;
                /// <summary>Triangle indices of the outer surface and of the inside faces.</summary>
                public int[] outer, inner;
                /// <summary>Bit 0: has an outer surface; bit 1: has inside faces.</summary>
                public int slots;
                /// <summary>m3.</summary>
                public float volume;

                Vector3 centre;
                bool measured;

                /// <summary>The middle of its bounds, in the part's own space (measured once).</summary>
                public Vector3 Centre
                {
                    get
                    {
                        if (measured) return centre;
                        measured = true;
                        if (vertices == null || vertices.Length == 0) return centre = Vector3.zero;
                        Vector3 lo = vertices[0], hi = vertices[0];
                        foreach (var v in vertices) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                        return centre = (lo + hi) * 0.5f;
                    }
                }

                /// <summary>
                /// Let go of the vertex data once its meshes are made, keeping the volume, the slots and the centre:
                /// all that is read of a part that stands waiting to break. The meshes hold the rest.
                /// </summary>
                public void Lighten()
                {
                    _ = Centre;
                    vertices = null; normals = null; tangents = null; uvs = null; outer = null; inner = null; hull = null;
                    LightenSurface();
                }

                /// <summary>The mesh (main thread only).</summary>
                public Mesh ToMesh(string name)
                {
                    var m = new Mesh { name = name };
                    if (vertices.Length > MadeMeshes.MostShort) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    m.SetVertices(vertices);
                    m.SetNormals(normals);
                    m.SetUVs(0, uvs);
                    m.SetTangents(tangents);
                    if (SetSurface(m)) { m.RecalculateBounds(); return m; }
                    m.subMeshCount = (slots & 1) + (slots >> 1);
                    int si = 0;
                    if ((slots & 1) != 0) m.SetTriangles(outer, si++);
                    if ((slots & 2) != 0) m.SetTriangles(inner, si);
                    m.RecalculateBounds();
                    return m;
                }

                /// <summary>
                /// Pull the part in towards its middle so that a gap of about <paramref name="gap"/> metres opens
                /// between it and its neighbours: the width of the cracks between pieces. Thread-safe.
                /// </summary>
                /// <param name="gap">The crack width, m. 0 leaves it as it is.</param>
                public void Shrink(float gap) => ShrinkBy(gap, out _);

                // The same, and by how much and towards where, for what must follow.
                internal float ShrinkBy(float gap, out Vector3 towards)
                {
                    towards = Vector3.zero;
                    if (gap <= 0f || vertices.Length == 0) return 1f;
                    Vector3 lo = vertices[0], hi = vertices[0];
                    foreach (var v in vertices) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                    Vector3 c = (lo + hi) * 0.5f;
                    float size = Mathf.Pow(Mathf.Max(volume, 1e-12f), 1f / 3f);
                    float k = Mathf.Clamp(1f - gap / size, 0.3f, 1f);
                    for (int i = 0; i < vertices.Length; i++) vertices[i] = c + (vertices[i] - c) * k;
                    for (int i = 0; i < hull.Length; i++) hull[i] = c + (hull[i] - c) * k;
                    volume *= k * k * k;
                    towards = c;
                    return k;
                }

                static readonly Vector3[] Around = Directions(96);
                [System.ThreadStatic] static HashSet<long> unique;
                [System.ThreadStatic] static Vector3[] points;

                static Vector3[] Directions(int n)
                {
                    // Evenly spread over the sphere (a Fibonacci spiral).
                    var d = new Vector3[n];
                    float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
                    for (int i = 0; i < n; i++)
                    {
                        float y = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - y * y);
                        d[i] = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                    }
                    return d;
                }

                /// <summary>
                /// The points of a light collision hull: only those that reach furthest in 96 directions, so cooking
                /// it costs a fraction of cooking every vertex. For a part made in play, where the cut must not
                /// hitch. Thread-safe: no Unity objects are touched.
                /// </summary>
                public Vector3[] LightHull()
                {
                    int count = GatherPoints();
                    if (count > Around.Length) count = KeepFurthest(count);
                    var result = new Vector3[count];
                    System.Array.Copy(points, result, count);
                    return result;
                }

                // Each point of the hull once (a corner is in the list once for every triangle that meets there), to 2 mm, into `points`.
                int GatherPoints()
                {
                    unique ??= new HashSet<long>();
                    points ??= new Vector3[1024];
                    unique.Clear();
                    int count = 0;
                    foreach (var v in hull)
                    {
                        long x = Mathf.RoundToInt(v.x * 500f) & 0x1FFFFF, y = Mathf.RoundToInt(v.y * 500f) & 0x1FFFFF, z = Mathf.RoundToInt(v.z * 500f) & 0x1FFFFF;
                        if (!unique.Add((x << 42) | (y << 21) | z)) continue;
                        if (count == points.Length) System.Array.Resize(ref points, count * 2);
                        points[count++] = v;
                    }

                    return count;
                }

                // Of so many points only the one that reaches furthest in each direction, at the front of `points`.
                static int KeepFurthest(int count)
                {
                    int kept = 0;
                    var p = points;
                    foreach (var d in Around)
                    {
                        float dx = d.x, dy = d.y, dz = d.z;
                        int best = kept; float most = float.NegativeInfinity;
                        for (int i = kept; i < count; i++)
                        {
                            float reach = p[i].x * dx + p[i].y * dy + p[i].z * dz;
                            if (reach > most) { most = reach; best = i; }
                        }

                        // (Those already kept sit in front and are not looked at again.)
                        (p[kept], p[best]) = (p[best], p[kept]);
                        kept++;
                    }

                    return kept;
                }

                /// <summary>A collision hull mesh from points alone: convex cooking reads only the points, a fan gives the mesh its triangles.</summary>
                public static Mesh HullMesh(string name, Vector3[] points)
                {
                    var fan = new int[Mathf.Max(0, points.Length - 2) * 3];
                    for (int i = 0; i + 2 < points.Length; i++) { fan[i * 3] = 0; fan[i * 3 + 1] = i + 1; fan[i * 3 + 2] = i + 2; }
                    return new Mesh { name = name + "_hull", vertices = points, triangles = fan };
                }

                /// <summary>Collision hull: the same triangles pulled 2 cm inside the bounds (a shrunk hull keeps resting fragments from jittering).</summary>
                public Mesh HullMesh(string name)
                {
                    var all = new int[outer.Length + inner.Length];
                    outer.CopyTo(all, 0); inner.CopyTo(all, outer.Length);
                    var m = new Mesh { name = name + "_hull" };
                    if (hull.Length > MadeMeshes.MostShort) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    m.vertices = hull;
                    m.triangles = all;
                    return m;
                }
            }

            /// <summary>Build the mesh arrays (thread-safe: no Unity objects are touched).</summary>
            public Arrays ToArrays(Matrix4x4 uvFrame)
            {
                int outside = Outside.Count, all = outside + Inside.Count;
                var a = new Arrays
                {
                    vertices = new Vector3[all], normals = new Vector3[all], uvs = new Vector2[all], tangents = new Vector4[all],
                    outer = new int[outside], inner = new int[all - outside],
                    slots = (outside > 0 ? 1 : 0) | (all > outside ? 2 : 0), volume = Volume(this)
                };
                AddFaces(Outside, 0, a.outer, a, uvFrame);
                AddFaces(Inside, outside, a.inner, a, uvFrame);
                for (int i = 0; i < all; i += 3) a.tangents[i] = a.tangents[i + 1] = a.tangents[i + 2] = TangentOf(a, i);
                a.hull = Shrunk(a.vertices);
                return a;
            }

            // Every triangle with corners of its own, from the given vertex on: all faces are flat.
            static void AddFaces(List<Vector3> t, int first, int[] corners, Arrays to, Matrix4x4 uvFrame)
            {
                bool plain = uvFrame.isIdentity;
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 normal = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]).normalized;
                    Vector3 looks = plain ? normal : uvFrame.MultiplyVector(normal);
                    // A sliver's normal can come out as nothing: it is given one, so no shader divides by it.
                    if (!IsUnit(normal)) normal = Vector3.up;
                    for (int c = i; c < i + 3; c++)
                    {
                        corners[c] = first + c;
                        to.vertices[first + c] = t[c];
                        to.normals[first + c] = normal;
                        to.uvs[first + c] = SurfaceUV.Project(plain ? t[c] : uvFrame.MultiplyPoint3x4(t[c]), looks);
                    }
                }
            }

            static bool IsUnit(Vector3 v) => v.sqrMagnitude > 0.5f && v.sqrMagnitude < 2f;

            // One tangent for a triangle, from how the UVs run across it.
            static Vector4 TangentOf(Arrays a, int i)
            {
                Vector3 e1 = a.vertices[i + 1] - a.vertices[i], e2 = a.vertices[i + 2] - a.vertices[i], n = a.normals[i];
                Vector2 d1 = a.uvs[i + 1] - a.uvs[i], d2 = a.uvs[i + 2] - a.uvs[i];
                float r = d1.x * d2.y - d2.x * d1.y;
                bool runs = Mathf.Abs(r) > 1e-12f;
                Vector3 t = runs ? (e1 * d2.y - e2 * d1.y) / r : e1;
                t = (t - n * Vector3.Dot(n, t)).normalized;
                Vector3 b = runs ? (e2 * d1.x - e1 * d2.x) / r : Vector3.Cross(n, t);
                float w = Vector3.Dot(Vector3.Cross(n, t), b) < 0f ? -1f : 1f;
                // A sliver has no direction to speak of, and a shader fed a zero or endless one draws nothing
                // sensible: it is given any direction across its normal.
                if (!IsUnit(t)) t = Across(n);
                return new Vector4(t.x, t.y, t.z, w);
            }

            // Points drawn in towards their middle, 2 cm on every side: loose shards do not start wedged into their neighbours.
            static Vector3[] Shrunk(Vector3[] points)
            {
                if (points.Length == 0) return points;
                Vector3 low = points[0], high = points[0];
                foreach (var p in points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
                Vector3 middle = (low + high) * 0.5f, size = high - low;
                var by = new Vector3(Drawn(size.x), Drawn(size.y), Drawn(size.z));
                return System.Array.ConvertAll(points, p => middle + Vector3.Scale(p - middle, by));

                static float Drawn(float length) => Mathf.Max(0.5f, 1f - 0.04f / Mathf.Max(length, 1e-3f));
            }

            /// <summary>A mesh of the part (see the overload with a frame).</summary>
            public Mesh ToMesh(string name) => ToMesh(name, out _, Matrix4x4.identity);
            /// <summary>A mesh of the part, and which of its two surfaces it has (see the overload with a frame).</summary>
            public Mesh ToMesh(string name, out int slots) => ToMesh(name, out slots, Matrix4x4.identity);

            /// <summary>
            /// Build a mesh with only the submeshes that have triangles (an empty submesh breaks the GI's
            /// surface cache). slots: bit 0 = outer surface present, bit 1 = inside present, in that order.
            /// </summary>
            /// <param name="name">The mesh's name.</param>
            /// <param name="slots">Which surfaces it has: bit 0 outer, bit 1 inside.</param>
            /// <param name="uvFrame">Maps this part's space to building space for <see cref="SurfaceUV"/>.</param>
            public Mesh ToMesh(string name, out int slots, Matrix4x4 uvFrame)
            {
                var a = ToArrays(uvFrame);
                slots = a.slots;
                return a.ToMesh(name);
            }
        }
    }
}
