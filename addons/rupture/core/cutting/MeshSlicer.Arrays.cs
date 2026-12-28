// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        public partial class Part
        {
            // What a piece carries over from the mesh it was cut from: colours, more UVs, several materials.
            public partial class Arrays
            {
                /// <summary>Vertex colours, or null when the mesh it was cut from has none (or its surface is not kept).</summary>
                public Color[] colours;

                // UV channels 1 to 3 of the mesh it was cut from; null, or an entry null: it has none.
                internal Vector4[][] moreUvs;

                // Its sub-meshes when they are more than one surface and one inside. Null: outer and inner are all.
                internal List<Layer> layers;

                // How many of its vertices are its own, before the decoration on it. 0: all.
                internal int bare;

                /// <summary>The triangles of a piece in one material.</summary>
                internal sealed class Layer
                {
                    public int[] triangles;
                    /// <summary>Its number among the materials of all that was cut together.</summary>
                    public int material;
                    /// <summary>Broken faces: drawn in that material's inside.</summary>
                    public bool inside;
                }

                /// <summary>Whether a sub-mesh of the mesh this makes is broken faces.</summary>
                internal bool IsInside(int sub) => layers != null ? layers[sub].inside : slots == 2 || sub == 1;

                /// <summary>How many sub-meshes the mesh this makes has.</summary>
                internal int SubMeshes => layers != null ? layers.Count : (slots & 1) + (slots >> 1);

                bool SetSurface(Mesh m)
                {
                    if (colours != null) VertexColours.Set(m, colours);
                    if (moreUvs != null)
                        for (int channel = 1; channel < moreUvs.Length; channel++)
                            if (moreUvs[channel] != null) m.SetUVs(channel, moreUvs[channel]);
                    if (layers == null) return false;
                    m.subMeshCount = layers.Count;
                    for (int i = 0; i < layers.Count; i++) m.SetTriangles(layers[i].triangles, i, false);
                    return true;
                }

                void LightenSurface()
                {
                    colours = null; moreUvs = null;
                    if (layers != null) foreach (var layer in layers) layer.triangles = null;
                }

                /// <summary>
                /// Decoration that goes with the piece: drawn with it and nothing else, so its volume, its middle and
                /// its hull stay as they are.
                /// </summary>
                /// <param name="triangles">The decoration's triangles, in the piece's space.</param>
                internal void Decorate(List<DecorationCutter.Triangle> triangles)
                {
                    if (triangles.Count == 0) return;
                    _ = Centre;   // (measured without it)
                    int n = vertices.Length;
                    if (bare == 0) bare = n;
                    bool coloured = colours != null || triangles.Exists(t => t.a.colour != Color.white || t.b.colour != Color.white || t.c.colour != Color.white);
                    MakeRoom(n + triangles.Count * 3, coloured);
                    var byMaterial = new SortedDictionary<int, List<int>>();
                    int at = n;
                    void Put(in DecorationCutter.Corner c, List<int> into)
                    {
                        vertices[at] = c.position; normals[at] = c.normal; tangents[at] = c.tangent; uvs[at] = c.uv;
                        if (coloured) colours[at] = c.colour;
                        into.Add(at++);
                    }
                    foreach (var t in triangles)
                    {
                        if (!byMaterial.TryGetValue(t.material, out var list)) byMaterial[t.material] = list = new List<int>();
                        Put(t.a, list); Put(t.b, list); Put(t.c, list);
                    }
                    foreach (var (material, list) in byMaterial) layers.Add(new Layer { triangles = list.ToArray(), material = material });
                }

                // For so many corners in all. With colours, those it has already are white if they had none.
                void MakeRoom(int count, bool coloured)
                {
                    int had = vertices.Length;
                    System.Array.Resize(ref vertices, count);
                    System.Array.Resize(ref normals, count);
                    System.Array.Resize(ref tangents, count);
                    System.Array.Resize(ref uvs, count);
                    if (coloured)
                    {
                        bool plain = colours == null;
                        System.Array.Resize(ref colours, count);
                        if (plain) System.Array.Fill(colours, Color.white, 0, had);
                    }

                    if (moreUvs == null) return;
                    for (int channel = 1; channel < moreUvs.Length; channel++)
                        if (moreUvs[channel] != null) System.Array.Resize(ref moreUvs[channel], count);
                }
            }
        }
    }
}
