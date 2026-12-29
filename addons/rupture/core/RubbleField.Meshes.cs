// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    // The meshes of a batch: one that is drawn, with a sub-mesh for each material, and one for each layer that things collide with (of each group, where it has groups).
    public partial class RubbleField
    {
        static readonly int[] BoxTriangles = { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };

        // Filled anew for each batch: one after another they cost no memory.
        static readonly List<Vector3> points = new(), normals = new();
        static readonly List<Vector4> tangents = new();
        static readonly List<Vector2> uvs = new();
        static readonly List<Material> materials = new();
        static readonly List<List<int>> triangles3 = new();     // per material

        static Mesh NewMesh(string name) => new() { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };

        static void BuildVisual(Batch b)
        {
            points.Clear(); normals.Clear(); tangents.Clear(); uvs.Clear(); materials.Clear();
            foreach (var list in triangles3) list.Clear();
            var toCell = Matrix4x4.Translate(-b.origin);
            foreach (var (mesh, sub, material, toWorld, group) in b.parts)
            {
                if (!RubbleGeometry.TryGet(mesh, out var drawn)) continue;
                int slot = materials.IndexOf(material);
                if (slot < 0)
                {
                    slot = materials.Count;
                    materials.Add(material);
                    if (triangles3.Count <= slot) triangles3.Add(new List<int>());
                }
                int from = triangles3[slot].Count;
                Append(drawn, sub, toCell * toWorld, triangles3[slot]);
                group?.Draws(slot, from, triangles3[slot].Count - from);
            }
            if (points.Count == 0) return;
            var visual = NewMesh("Rubble");
            visual.SetVertices(points); visual.SetNormals(normals); visual.SetTangents(tangents); visual.SetUVs(0, uvs);
            visual.subMeshCount = materials.Count;
            for (int s = 0; s < materials.Count; s++) visual.SetTriangles(triangles3[s], s, false);
            visual.RecalculateBounds();
            b.visual = visual;
            b.looks = materials.ToArray();
        }

        // One sub-mesh of a mesh, where it lies in the cell.
        static void Append(RubbleGeometry.Drawn drawn, int sub, Matrix4x4 toCell, List<int> to)
        {
            int first = drawn.first[sub], end = first + drawn.count[sub], moved = points.Count - first, all = drawn.points.Length;
            bool hasNormals = drawn.normals.Length == all, hasTangents = drawn.tangents.Length == all, hasUVs = drawn.uvs.Length == all;
            for (int i = first; i < end; i++)
            {
                points.Add(toCell.MultiplyPoint3x4(drawn.points[i]));
                normals.Add(hasNormals ? toCell.MultiplyVector(drawn.normals[i]).normalized : Vector3.up);
                tangents.Add(hasTangents ? Turned(drawn.tangents[i], toCell) : new Vector4(1f, 0f, 0f, 1f));
                uvs.Add(hasUVs ? drawn.uvs[i] : Vector2.zero);
            }
            foreach (int i in drawn.triangles[sub]) to.Add(i + moved);
        }

        static Vector4 Turned(Vector4 tangent, Matrix4x4 by)
        {
            Vector3 way = by.MultiplyVector(tangent).normalized;
            return new Vector4(way.x, way.y, way.z, tangent.w);
        }

        static void BuildCollision(Batch b)
        {
            var layers = new Dictionary<(int layer, Group group), (List<Vector3> points, List<int> triangles)>();
            (List<Vector3> points, List<int> triangles) Of(int layer, Group group)
            {
                if (!layers.TryGetValue((layer, group), out var of)) layers[(layer, group)] = of = (new List<Vector3>(), new List<int>());
                return of;
            }
            foreach (var (centre, rotation, size, layer, group) in b.boxes)
            {
                var (corners, numbers) = Of(layer, group);
                int at = corners.Count;
                for (int c = 0; c < 8; c++)
                    corners.Add(centre - b.origin + rotation * Vector3.Scale(size, new Vector3((c & 1) - 0.5f, ((c >> 1) & 1) - 0.5f, ((c >> 2) & 1) - 0.5f)));
                foreach (int i in BoxTriangles) numbers.Add(at + i);
            }
            foreach (var (hull, toWorld, layer, group) in b.hulls)
            {
                if (!RubbleGeometry.TryGetSolid(hull, out var own, out var ofHull)) continue;
                var (corners, numbers) = Of(layer, group);
                int at = corners.Count;
                foreach (var p in own) corners.Add(toWorld.MultiplyPoint3x4(p) - b.origin);
                foreach (int i in ofHull) numbers.Add(at + i);
            }
            foreach (var ((layer, group), (corners, numbers)) in layers)
            {
                if (numbers.Count == 0) continue;
                var mesh = NewMesh("Rubble collision");
                mesh.SetVertices(corners);
                mesh.SetTriangles(numbers, 0, false);
                mesh.RecalculateBounds();
                b.collision.Add((layer, mesh, group));
            }
        }
    }
}
