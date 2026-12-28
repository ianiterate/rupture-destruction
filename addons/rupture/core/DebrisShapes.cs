// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The meshes of the shapes debris comes in: solids of one metre, scaled for each piece.</summary>
    sealed class DebrisShapes : IDisposable
    {
        const int Count = 3;            // of DebrisShape
        static readonly int[][] Faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 } };

        readonly Mesh[] meshes = new Mesh[Count];

        /// <summary>Initializes a new instance of the <see cref="DebrisShapes"/> class.</summary>
        internal DebrisShapes()
        {
            for (int i = 0; i < Count; i++) meshes[i] = Make((DebrisShape)i);
        }

        /// <summary>The mesh of one shape.</summary>
        /// <param name="shape">The shape.</param>
        /// <returns>The mesh. It is destroyed with this.</returns>
        internal Mesh Of(DebrisShape shape) => meshes[(int)shape];

        /// <summary>All shapes in one mesh: the whole part of u says which shape a point belongs to.</summary>
        /// <returns>The mesh, for the caller to destroy.</returns>
        internal Mesh Together()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int shape = 0; shape < Count; shape++)
            {
                var one = meshes[shape];
                int at = points.Count;
#pragma warning disable UNT0042 // Each is read once per mesh: three meshes, once, at start-up.
                points.AddRange(one.vertices); normals.AddRange(one.normals); tangents.AddRange(one.tangents);
#pragma warning restore UNT0042
                foreach (var uv in one.uv) uvs.Add(new Vector2(uv.x + shape, uv.y));
                foreach (int corner in one.triangles) triangles.Add(at + corner);
            }
            var all = new Mesh { name = "Rupture debris (all shapes)", hideFlags = HideFlags.HideAndDontSave };
            all.SetVertices(points); all.SetNormals(normals); all.SetTangents(tangents); all.SetUVs(0, uvs); all.SetTriangles(triangles, 0);
            all.RecalculateBounds();
            return all;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var mesh in meshes) Disposal.Destroy(mesh);
        }

        // A box whose corners are pulled about, so chunks and shards do not read as boxes; a brick stays square.
        static Mesh Make(DebrisShape shape)
        {
            var corner = new Vector3[8];
            var dice = new Dice(0x1234567u + (uint)shape * 7919u);
            float Next() => (dice.Bits() & 0xFFFFu) / 65536f - 0.5f;
            float jitter = shape == DebrisShape.Brick ? 0f : shape == DebrisShape.Shard ? 0.35f : 0.28f;
            for (int c = 0; c < 8; c++)
                corner[c] = new Vector3((c & 1) - 0.5f + Next() * jitter, ((c >> 1) & 1) - 0.5f + Next() * jitter, ((c >> 2) & 1) - 0.5f + Next() * jitter);
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            foreach (var face in Faces)
            {
                Vector3 a = corner[face[0]], b = corner[face[1]], c = corner[face[2]], d = corner[face[3]];
                Vector3 normal = Vector3.Cross(b - a, d - a).normalized;
                if (Vector3.Dot(normal, (a + b + c + d) * 0.25f) < 0f) { normal = -normal; (b, d) = (d, b); }
                int at = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                for (int k = 0; k < 4; k++) normals.Add(normal);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0.3f, 0)); uvs.Add(new Vector2(0.3f, 0.3f)); uvs.Add(new Vector2(0, 0.3f));
                triangles.Add(at); triangles.Add(at + 1); triangles.Add(at + 2); triangles.Add(at); triangles.Add(at + 2); triangles.Add(at + 3);
            }
            var mesh = new Mesh { name = "Rupture debris " + shape, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
