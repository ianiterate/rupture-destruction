// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Text;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    // Decoration: kept beside the shapes and never in them, so an element is cut, joined and weighed the same with it as without.
    public static partial class StructureBaker
    {
        sealed class Decorations
        {
            public readonly List<BakedDecoration> baked = new();
            /// <summary>For each of them its triangles as they were given, for the sections: one sub-mesh per material.</summary>
            public readonly List<Mesh> plain = new();
            readonly Dictionary<string, int> made = new();

            /// <summary>The number of an element's decoration (0: none), made if no element before it had the same.</summary>
            public int NumberOf(BakeElement element, int shape, BakedShape cut, List<Material> materials, List<Mesh> meshes)
            {
                if (element.decorations == null || element.decorations.Count == 0) return 0;
                string key = KeyOf(element, shape);
                if (made.TryGetValue(key, out int number)) return number;
                var cutter = new DecorationCutter(p => NearestPiece(cut, p));
                foreach (var d in element.decorations)
                    if (d.mesh)
                        cutter.Add(DecorationCutter.Read(d.mesh, d.toElement, sub => MaterialOf(d, sub, materials)), d.wholeBelow);
                if (cutter.shared.Count == 0) return made[key] = 0;
                baked.Add(Store(cutter.shared, cut.pieces.Length, element.name, meshes));
                plain.Add(Plain(cutter.plain, baked[^1].materials));
                return made[key] = baked.Count;
            }

            // The number of the material a sub-mesh of a decoration is drawn with. Below zero: it has none, and is left out.
            static int MaterialOf(BakeDecoration decoration, int sub, List<Material> materials)
            {
                var own = decoration.materials;
                if (own == null || own.Length == 0) return -1;
                var material = own[Mathf.Min(sub, own.Length - 1)];
                return material ? Index(materials, material) : -1;
            }

            static string KeyOf(BakeElement element, int shape)
            {
                var key = new StringBuilder().Append(shape);
                foreach (var d in element.decorations)
                {
                    if (!d.mesh) continue;
                    key.Append('/').Append(d.mesh.GetEntityId().ToString()).Append('/').Append(Mathf.RoundToInt(d.wholeBelow * 1000f));
                    for (int k = 0; k < 16; k++) key.Append(',').Append(Mathf.RoundToInt(d.toElement[k] * 10000f));
                    if (d.materials != null) foreach (var m in d.materials) key.Append(';').Append(m ? m.GetEntityId().ToString() : "-");
                }
                return key.ToString();
            }

            public void Forget() { foreach (var mesh in plain) Object.DestroyImmediate(mesh); }
        }

        // The piece whose outer surface is nearest to a point of the shape.
        static int NearestPiece(BakedShape shape, Vector3 point)
        {
            if (shape.pieces.Length == 1) return 0;
            var surface = SurfaceOf(shape.pieceMesh);
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < shape.pieces.Length; i++)
            {
                var piece = shape.pieces[i];
                if (piece.bounds.SqrDistance(point) >= bestD) continue;
                float d = Nearest(surface, piece.subMeshSurface >= 0 ? piece.subMeshSurface : piece.subMeshInside, point);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // Collects corners into one mesh, sub-mesh by sub-mesh.
        sealed class MeshWriter
        {
            readonly List<DecorationCutter.Corner> corners = new();
            readonly Dictionary<DecorationCutter.Corner, int> numberOf = new();
            readonly List<List<int>> subs = new();

            public MeshWriter(int subMeshes)
            {
                for (int s = 0; s < subMeshes; s++) subs.Add(new List<int>());
            }

            /// <summary>What a piece has in one material: in that material's sub-mesh, without what only shows once it is broken off, and in one of its own.</summary>
            public void AddPart(List<DecorationCutter.Triangle> part, int together, int own)
            {
                // (It shares no corner with what came before, so its corners lie in one run.)
                numberOf.Clear();
                foreach (var t in part)
                {
                    if (!t.cap) Add(together, t);
                    Add(own, t);
                }
            }

            public void Add(int sub, DecorationCutter.Triangle t) { Add(sub, t.a); Add(sub, t.b); Add(sub, t.c); }

            void Add(int sub, in DecorationCutter.Corner c)
            {
                if (!numberOf.TryGetValue(c, out int number)) { numberOf[c] = number = corners.Count; corners.Add(c); }
                subs[sub].Add(number);
            }

            // (Position, normal, tangent, one texture coordinate and colours, as every baked mesh has: only those are drawn merged.)
            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = corners.Count > MadeMeshes.MostShort ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(corners.ConvertAll(c => c.position)); mesh.SetNormals(corners.ConvertAll(c => c.normal));
                mesh.SetTangents(corners.ConvertAll(c => c.tangent)); mesh.SetUVs(0, corners.ConvertAll(c => c.uv));
                if (corners.Exists(c => c.colour != Color.white)) VertexColours.Set(mesh, corners.ConvertAll(c => c.colour));
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        static BakedDecoration Store(List<DecorationCutter.Triangle> triangles, int pieces, string name, List<Mesh> meshes)
        {
            var used = new SortedSet<int>();
            var parts = new Dictionary<(int piece, int material), List<DecorationCutter.Triangle>>();
            foreach (var t in triangles)
            {
                used.Add(t.material);
                if (!parts.TryGetValue((t.piece, t.material), out var part)) parts[(t.piece, t.material)] = part = new List<DecorationCutter.Triangle>();
                part.Add(t);
            }
            var materials = new List<int>(used);
            var baked = new BakedDecoration { materials = materials.ToArray(), firstPart = new int[pieces + 1] };
            // Parts are numbered piece by piece...
            var numberOf = new Dictionary<(int piece, int material), int>();
            for (int k = 0; k < pieces; k++)
            {
                baked.firstPart[k] = numberOf.Count;
                foreach (int m in materials) if (parts.ContainsKey((k, m))) numberOf.Add((k, m), numberOf.Count);
            }
            baked.firstPart[pieces] = numberOf.Count;
            baked.partMaterials = new int[numberOf.Count];
            foreach (var (part, number) in numberOf) baked.partMaterials[number] = part.material;
            // ...and written material by material, so the corners of each material lie in one run too.
            var mesh = new MeshWriter(materials.Count + numberOf.Count);
            for (int m = 0; m < materials.Count; m++)
                for (int k = 0; k < pieces; k++)
                    if (parts.TryGetValue((k, materials[m]), out var part)) mesh.AddPart(part, m, materials.Count + numberOf[(k, materials[m])]);
            baked.mesh = mesh.ToMesh(name + " decoration");
            meshes.Add(baked.mesh);
            return baked;
        }

        static Mesh Plain(List<DecorationCutter.Triangle> triangles, int[] materials)
        {
            var mesh = new MeshWriter(materials.Length);
            foreach (var t in triangles) mesh.Add(System.Array.IndexOf(materials, t.material), t);
            return mesh.ToMesh("decoration");
        }
    }
}
