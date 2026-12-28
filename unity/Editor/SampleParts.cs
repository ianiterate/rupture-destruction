using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>What the sample objects are made of.</summary>
    static class SampleParts
    {
        /// <summary>A box of its own under a building's root.</summary>
        /// <param name="root">The building.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="centre">Its middle, in the building's space.</param>
        /// <param name="size">m.</param>
        /// <param name="material">What it looks like.</param>
        /// <returns>The box, with no collider: a baked building has its own.</returns>
        internal static GameObject Box(GameObject root, string name, Vector3 centre, Vector3 size, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = centre;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(name, size);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A box round its own middle, its UVs in metres on every face, so a tiling texture keeps its scale on a wall and a slab alike.</summary>
        /// <param name="name">The mesh's name.</param>
        /// <param name="size">m.</param>
        /// <returns>The mesh.</returns>
        internal static Mesh BoxMesh(string name, Vector3 size)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            Vector3 h = size * 0.5f;
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                // Two axes across the face, turned so the face looks along n.
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, n);
                Vector3 v = Vector3.Cross(n, u);
                int first = points.Count;
                foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    var p = Vector3.Scale(n + u * a + v * b, h);
                    points.Add(p);
                    uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)));
                }

                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            return Solid(name, points, uvs, triangles);
        }

        /// <summary>A closed mesh with its faces out, whichever way round its triangles came.</summary>
        /// <param name="name">The mesh's name.</param>
        /// <param name="points">Its points.</param>
        /// <param name="uvs">Their places in the texture.</param>
        /// <param name="triangles">Its triangles, all the same way round.</param>
        /// <returns>The mesh.</returns>
        internal static Mesh Solid(string name, List<Vector3> points, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (Fracture.SignedVolume(MeshSlicer.FromMesh(mesh)) < 0f)
            {
                for (int i = 0; i < triangles.Count; i += 3) triangles.Reverse(i + 1, 2);
                mesh.SetTriangles(triangles, 0);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>One of the package's sample materials.</summary>
        /// <param name="name">Its name.</param>
        /// <returns>The render pipeline's default where it is missing.</returns>
        internal static Material Sample(string name)
        {
            var m = BreakableBuildingBaker.PackageMaterial(name);
            if (m && m.shader && m.shader.isSupported) return m;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            return pipeline ? pipeline.defaultMaterial : AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
        }
    }
}
