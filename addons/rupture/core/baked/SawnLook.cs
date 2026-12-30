// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Draws the pieces of a baked building that were sawn, those of one element that go the same way in one mesh.</summary>
    sealed class SawnLook : System.IDisposable
    {
        readonly BakedBuilding building;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly SawnPieces sawn;

        // What is drawn as one: its pieces, and the mesh that was made of them.
        sealed class Group
        {
            public readonly List<int> pieces = new();
            public Matrix4x4 frame;
            public Mesh mesh;
            public int[] materials;
            public int made;            // (what it was made of, in one number)
        }

        readonly Dictionary<(int ride, int element), Group> all = new();
        readonly List<(int, int)> unused = new();
        readonly Dictionary<int, (int made, Mesh mesh, int[] materials)> alone = new();
        readonly List<Vector3> points = new(), normals = new();
        readonly List<Vector4> tangents = new();
        readonly List<Vector2> uvs = new();

        /// <summary>Initializes a new instance of the <see cref="SawnLook"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal SawnLook(BakedBuilding building)
        {
            this.building = building;
            pieces = building.pieces;
            bodies = building.bodies;
            sawn = building.sawn;
        }

        /// <summary>How many meshes it draws (for the tests).</summary>
        internal int Drawn => all.Count;

        /// <summary>Every frame: draws them where they are.</summary>
        /// <param name="root">Where the building stands.</param>
        internal void Draw(Matrix4x4 root)
        {
            if (!sawn.Any && all.Count == 0) return;
            using var perf = RupturePerf.Measure("Sawn.Draw");
            foreach (var group in all.Values) group.pieces.Clear();
            foreach (int g in sawn.Numbers) Gather(g, root);
            foreach (var (key, group) in all)
            {
                if (group.pieces.Count == 0) { unused.Add(key); continue; }
                Renew(group);
                for (int sub = 0; sub < group.materials.Length; sub++) DrawPart(group.mesh, sub, group.materials[sub], group.frame);
            }

            foreach (var key in unused)
            {
                Disposal.Destroy(all[key].mesh);
                all.Remove(key);
            }

            unused.Clear();
        }

        void Gather(int g, Matrix4x4 root)
        {
            int m = pieces.elementOf[g], ride = building.replay != null ? building.replay.RideOf(m, g) : pieces.state[g];
            if (ride < Standing || !sawn.Has(g) || !FrameOf(g, ride, root, out var frame)) return;
            if (!all.TryGetValue((ride, m), out var group)) all[(ride, m)] = group = new Group();
            group.frame = frame;
            group.pieces.Add(g);
        }

        bool FrameOf(int g, int ride, Matrix4x4 root, out Matrix4x4 frame)
        {
            if (building.replay != null) return building.replay.FrameOf(false, g, root, out frame, out _);
            bool rides = ride >= 0 && bodies.all[ride] && bodies.all[ride].active;
            frame = rides ? bodies.all[ride].Frame : root;
            return rides || ride == Standing;
        }

        // Makes its mesh anew when it is of other bits than it was.
        void Renew(Group group)
        {
            var hash = default(System.HashCode);
            foreach (int g in group.pieces) if (sawn.Has(g, out var its)) foreach (var bit in its) hash.Add(bit);
            int made = hash.ToHashCode();
            if (group.mesh && group.made == made) return;
            group.made = made;
            var bits = new List<SawnBit>();
            foreach (int g in group.pieces) if (sawn.Has(g, out var its)) bits.AddRange(its);
            Disposal.Destroy(group.mesh);
            (group.mesh, group.materials) = Make(bits);
        }

        /// <summary>The mesh of one piece by itself, in the building's space, and the material of each part of it: for the rubble it is merged into.</summary>
        internal (Mesh mesh, int[] materials) MeshOf(int piece)
        {
            if (alone.TryGetValue(piece, out var known) && known.made == sawn.Changes) return (known.mesh, known.materials);
            Drop(known.mesh);
            var (mesh, materials) = Make(sawn.Has(piece, out var bits) ? bits : new List<SawnBit>());
            alone[piece] = (sawn.Changes, mesh, materials);
            return (mesh, materials);
        }

        (Mesh, int[]) Make(List<SawnBit> bits)
        {
            points.Clear(); normals.Clear(); tangents.Clear(); uvs.Clear();
            var parts = new SortedDictionary<int, List<int>>();
            foreach (var bit in bits)
                foreach (var skin in bit.skins)
                {
                    if (!parts.TryGetValue(skin.material, out var part)) parts[skin.material] = part = new List<int>();
                    foreach (var corner in skin.corners)
                    {
                        part.Add(points.Count);
                        points.Add(corner.at); normals.Add(corner.normal); tangents.Add(corner.tangent); uvs.Add(corner.uv);
                    }
                }

            var mesh = new Mesh { name = "Rupture sawn", hideFlags = HideFlags.HideAndDontSave };
            if (points.Count > MadeMeshes.MostShort) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = parts.Count;
            var materials = new int[parts.Count];
            int sub = 0;
            foreach (var (material, triangles) in parts)
            {
                materials[sub] = material;
                mesh.SetTriangles(triangles, sub++);
            }

            mesh.RecalculateBounds();
            return (mesh, materials);
        }

        void DrawPart(Mesh mesh, int sub, int number, Matrix4x4 at)
        {
            var material = number >= 0 && number < building.structure.materials.Length ? building.structure.materials[number] : null;
            if (material) Graphics.RenderMesh(new RenderParams(material) { shadowCastingMode = building.shadows, receiveShadows = true, layer = building.layer }, mesh, sub, at);
        }

        static void Drop(Mesh mesh)
        {
            if (!mesh) return;
            RubbleGeometry.Forget(mesh);
            Disposal.Destroy(mesh);
        }

        /// <summary>None is sawn any more.</summary>
        public void Dispose()
        {
            foreach (var group in all.Values) Disposal.Destroy(group.mesh);
            foreach (var (_, mesh, _) in alone.Values) Drop(mesh);
            all.Clear();
            alone.Clear();
        }
    }
}
