// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The surface of the meshes something is cut from: for any point on it the normal, tangent, UVs, colour and
    /// material it had. A cut works on the shape alone; afterwards each piece looks up here what its outside
    /// looked like, so no way of cutting has to carry it along. Read on the main thread, used on any.
    /// </summary>
    sealed class SurfaceMap
    {
        const int Channels = 4;

        Vector3[] corners, normals;
        Vector4[] tangents;
        Vector2[] uvs;
        Color[] colours;
        Vector4[][] more;
        int[] material, solid;
        bool[] textured;
        TriangleGrid grid;
        float within, close;

        /// <summary>Collects the meshes of a <see cref="SurfaceMap"/>.</summary>
        public sealed class Builder
        {
            readonly List<Vector3> corners = new(), normals = new();
            readonly List<Vector4> tangents = new();
            readonly List<Vector2> uvs = new();
            readonly List<Color> colours = new();
            readonly List<Vector4>[] more = { null, new(), new(), new() };
            readonly bool[] has = new bool[Channels];
            readonly List<int> material = new(), solid = new();
            readonly List<bool> textured = new();
            bool coloured;

            /// <summary>Takes in a mesh's surface.</summary>
            /// <param name="mesh">The mesh, in the space of the cut.</param>
            /// <param name="firstMaterial">The number of its first sub-mesh's material; the others follow.</param>
            /// <param name="solidOf">The number of the solid each sub-mesh belongs to.</param>
            public void Add(PlacedMesh mesh, int firstMaterial, int[] solidOf)
            {
                coloured |= mesh.HasColours;
                var channels = new List<Vector4>[Channels];
                for (int k = 1; k < Channels; k++)
                {
                    channels[k] = mesh.MoreUvs(k);
                    has[k] |= channels[k].Count == mesh.Count;
                }
                for (int sub = 0; sub < mesh.Subs; sub++)
                {
                    var at = mesh.Triangles(sub);
                    for (int i = 0; i < at.Length; i++)
                    {
                        if (i % 3 == 0) { material.Add(firstMaterial + sub); solid.Add(solidOf[sub]); textured.Add(mesh.HasUvs); }
                        corners.Add(mesh.Position(at[i]));
                        normals.Add(mesh.Normal(at[i]));
                        tangents.Add(mesh.Tangent(at[i]));
                        uvs.Add(mesh.Uv(at[i]));
                        colours.Add(mesh.Colour(at[i]));
                        for (int m = 1; m < Channels; m++) more[m].Add(at[i] < channels[m].Count ? channels[m][at[i]] : Vector4.zero);
                    }
                }
            }

            /// <summary>The map of all that was added.</summary>
            /// <param name="moved">How far the shape that is cut may lie from the meshes, m (a sheet given thickness).</param>
            public SurfaceMap Build(float moved)
            {
                var at = corners.ToArray();
                float size = 0f;
                foreach (var p in at) size = Mathf.Max(size, (p - at[0]).sqrMagnitude);
                var map = new SurfaceMap
                {
                    corners = at, normals = normals.ToArray(), tangents = tangents.ToArray(), uvs = uvs.ToArray(),
                    colours = coloured ? colours.ToArray() : null, material = material.ToArray(), solid = solid.ToArray(), textured = textured.ToArray(),
                    close = Mathf.Max(1e-4f, Mathf.Sqrt(size) * 1e-3f),
                };
                map.within = moved + map.close;
                map.grid = new TriangleGrid(at, map.solid);
                for (int k = 1; k < Channels; k++)
                    if (has[k]) (map.more ??= new Vector4[Channels][])[k] = more[k].ToArray();
                return map;
            }
        }

        /// <summary>Makes room in a piece for all this surface carries.</summary>
        public void Prepare(MeshSlicer.Part.Arrays piece)
        {
            int n = piece.vertices.Length;
            if (colours != null)
            {
                piece.colours = new Color[n];
                System.Array.Fill(piece.colours, Color.white);
            }
            if (more == null) return;
            piece.moreUvs = new Vector4[Channels][];
            for (int k = 1; k < Channels; k++) if (more[k] != null) piece.moreUvs[k] = new Vector4[n];
        }

        /// <summary>
        /// Gives one triangle of a piece back what the surface had there.
        /// </summary>
        /// <param name="piece">The piece, prepared.</param>
        /// <param name="first">The triangle's first vertex; the other two follow it.</param>
        /// <param name="ofSolid">The solid it was cut from.</param>
        /// <returns>The number of its material, or -1 when it is not part of the surface (a hole that was closed).</returns>
        public int Dress(MeshSlicer.Part.Arrays piece, int first, int ofSolid)
        {
            var v = piece.vertices;
            Vector3 a = v[first], b = v[first + 1], c = v[first + 2];
            Vector3 cross = Vector3.Cross(b - a, c - a), middle = (a + b + c) / 3f;
            float longest = Mathf.Max((b - a).sqrMagnitude, (c - b).sqrMagnitude, (a - c).sqrMagnitude);
            // A sliver faces no way to speak of: the nearest triangle, whichever way that faces.
            bool sliver = cross.magnitude < longest * 1e-3f;
            bool back = false;
            int on = grid.Nearest(middle, within, sliver ? TriangleGrid.Facing.Any : TriangleGrid.Facing.Same, cross.normalized, ofSolid);
            if (on < 0 && !sliver)
            {
                // The back of a sheet that was given thickness wears what its front does.
                on = grid.Nearest(middle, within, TriangleGrid.Facing.Opposite, cross.normalized, ofSolid);
                back = on >= 0;
            }
            // A splinter so small that rounding turned it: it still lies on the surface.
            if (on < 0) on = grid.Nearest(middle, close, TriangleGrid.Facing.Any, default, ofSolid);
            if (on < 0) return -1;
            for (int k = 0; k < 3; k++) Corner(piece, first + k, on, back);
            return material[on];
        }

        void Corner(MeshSlicer.Part.Arrays piece, int i, int on, bool back)
        {
            Vector3 p = piece.vertices[i];
            Vector3 w = Weights(on, p);
            // A corner past the triangle's edge (a sliver, or a face that lies over several of the surface's
            // triangles) goes by the one it lies on, and never by what this one would be if it went on.
            if (Mathf.Min(w.x, w.y, w.z) < -1e-3f)
            {
                int own = grid.Nearest(p, within, TriangleGrid.Facing.Same, grid.NormalOf(on), solid[on]);
                if (own >= 0 && material[own] == material[on]) on = own;
                w = Weights(on, Geometry.Closest(p, corners[3 * on], corners[3 * on + 1], corners[3 * on + 2]));
            }
            int a = 3 * on, b = a + 1, c = a + 2;
            Vector3 n = (normals[a] * w.x + normals[b] * w.y + normals[c] * w.z).normalized;
            if (n.sqrMagnitude > 0.5f) piece.normals[i] = back ? -n : n;
            if (textured[on]) LayTexture(piece, i, on, w, back);
            if (colours != null)
            {
                Color mixed = colours[a] * w.x + colours[b] * w.y + colours[c] * w.z;
                piece.colours[i] = new Color(Mathf.Max(0f, mixed.r), Mathf.Max(0f, mixed.g), Mathf.Max(0f, mixed.b), Mathf.Max(0f, mixed.a));
            }
            if (more == null) return;
            for (int k = 1; k < Channels; k++)
                if (more[k] != null) piece.moreUvs[k][i] = more[k][a] * w.x + more[k][b] * w.y + more[k][c] * w.z;
        }

        void LayTexture(MeshSlicer.Part.Arrays piece, int i, int on, Vector3 w, bool back)
        {
            int a = 3 * on, b = a + 1, c = a + 2;
            Vector4 t = tangents[a] * w.x + tangents[b] * w.y + tangents[c] * w.z;
            Vector3 along = new Vector3(t.x, t.y, t.z).normalized;
            if (along.sqrMagnitude > 0.5f) piece.tangents[i] = new Vector4(along.x, along.y, along.z, back ? -tangents[a].w : tangents[a].w);
            piece.uvs[i] = uvs[a] * w.x + uvs[b] * w.y + uvs[c] * w.z;
        }

        // How much of each corner of a triangle there is at a point.
        Vector3 Weights(int triangle, Vector3 p)
        {
            Vector3 a = corners[3 * triangle], ab = corners[3 * triangle + 1] - a, ac = corners[3 * triangle + 2] - a, ap = p - a;
            float d00 = Vector3.Dot(ab, ab), d01 = Vector3.Dot(ab, ac), d11 = Vector3.Dot(ac, ac), d20 = Vector3.Dot(ap, ab), d21 = Vector3.Dot(ap, ac);
            float all = d00 * d11 - d01 * d01;
            if (all <= 1e-12f * d00 * d11 || all <= 0f) return new Vector3(1f, 0f, 0f);
            float v = (d11 * d20 - d01 * d21) / all, w = (d00 * d21 - d01 * d20) / all;
            return new Vector3(1f - v - w, v, w);
        }
    }
}
