// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>All the marks or cracks that move as one, in one mesh, with a part for each way they are drawn (see <see cref="MarkDrawing"/>).</summary>
    sealed class MarkMesh : IDisposable
    {
        // Filled anew for each mesh: one after another they cost no memory.
        static readonly List<Vector3> points = new(), normals = new();
        static readonly List<Vector4> across = new();
        static readonly List<Vector2> places = new();
        static readonly List<int>[] parts = { new(), new(), new(), new() };

        Mesh mesh;

        /// <summary>How many corners it draws.</summary>
        internal int Corners { get; private set; }

        /// <summary>Whether nothing was added since it began.</summary>
        internal static bool Nothing => points.Count == 0;

        /// <summary>Begins anew, with nothing in it.</summary>
        internal static void Begin()
        {
            points.Clear(); normals.Clear(); across.Clear(); places.Clear();
            foreach (var part in parts) part.Clear();
        }

        /// <summary>Adds what one mark covers.</summary>
        /// <param name="corners">Three for each triangle, in the space of the mesh.</param>
        /// <param name="inGlass">Whether it is a mark in glass.</param>
        internal static void Add(MarkCorner[] corners, bool inGlass)
        {
            var to = parts[inGlass ? MarkDrawing.MarkInGlass : MarkDrawing.MarkOnSolid];
            foreach (var corner in corners)
            {
                to.Add(points.Count);
                points.Add(corner.at);
                normals.Add(corner.normal);
                across.Add(corner.across);
                places.Add(corner.uv);
            }
        }

        /// <summary>Adds the cracks along some of the lines between pieces.</summary>
        /// <param name="lines">The cracks of what they are in.</param>
        /// <param name="from">The first of the lines.</param>
        /// <param name="end">The one after the last.</param>
        internal static void Add(CrackLines lines, int from, int end)
        {
            var to = parts[lines.clear ? MarkDrawing.CrackInGlass : MarkDrawing.CrackInSolid];
            int begin = points.Count - lines.first[from];
            for (int s = from; s < end; s++)
                for (int i = lines.first[s]; i + 3 < lines.first[s + 1]; i += 2)
                {
                    int at = begin + i;
                    to.Add(at); to.Add(at + 1); to.Add(at + 2);
                    to.Add(at + 2); to.Add(at + 1); to.Add(at + 3);
                }

            // (All of them at once is what happens most, and much quicker so.)
            if (from == 0 && end == lines.first.Length - 1)
            {
                points.AddRange(new ArraySegment<Vector3>(lines.at, 0, lines.count));
                normals.AddRange(new ArraySegment<Vector3>(lines.normals, 0, lines.count));
                across.AddRange(new ArraySegment<Vector4>(lines.across, 0, lines.count));
                places.AddRange(new ArraySegment<Vector2>(lines.wide, 0, lines.count));
            }
            else
            {
                for (int i = lines.first[from]; i < lines.first[end]; i++)
                {
                    points.Add(lines.at[i]);
                    normals.Add(lines.normals[i]);
                    across.Add(lines.across[i]);
                    places.Add(lines.wide[i]);
                }
            }
        }

        /// <summary>Makes the mesh of what was added.</summary>
        internal void End()
        {
            Corners = points.Count;
            if (!mesh)
            {
                if (Corners == 0) return;
                mesh = new Mesh { name = "Marks", hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.MarkDynamic();
            }

            mesh.Clear();
            if (Corners == 0) return;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetTangents(across); mesh.SetUVs(0, places);
            mesh.subMeshCount = parts.Length;
            for (int sub = 0; sub < parts.Length; sub++) mesh.SetTriangles(parts[sub], sub, false);
            mesh.RecalculateBounds();
        }

        /// <summary>Draws them for this frame.</summary>
        /// <param name="at">Where what bears them is.</param>
        /// <param name="layer">The layer they are drawn in.</param>
        internal void Draw(Matrix4x4 at, int layer)
        {
            if (Corners == 0) return;
            for (int sub = 0; sub < parts.Length; sub++)
                if (mesh.GetIndexCount(sub) > 0) MarkDrawing.Draw(mesh, sub, at, layer);
        }

        /// <summary>Hands them to a batch of rubble, which they are part of from then on. (The rubble field reads the mesh when the batch is handed in: forget it after that.)</summary>
        /// <param name="batch">The batch.</param>
        /// <param name="at">Where what bears them lies.</param>
        internal void Hand(RubbleField.Batch batch, Matrix4x4 at)
        {
            if (Corners == 0) return;
            RubbleGeometry.Forget(mesh);
            for (int sub = 0; sub < parts.Length; sub++)
                if (mesh.GetIndexCount(sub) > 0) batch.Add(mesh, sub, MarkDrawing.MaterialOf(sub), at);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            RubbleGeometry.Forget(mesh);
            Disposal.Drop(ref mesh);
            Corners = 0;
        }
    }
}
