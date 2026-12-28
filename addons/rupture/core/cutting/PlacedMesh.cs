// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>A mesh as it lies in another space: where its corners come to be there, and what it wears. (Made on the main thread.)</summary>
    sealed class PlacedMesh
    {
        readonly Mesh mesh;
        readonly Matrix4x4 place, lean;
        readonly bool mirrored;
        readonly Vector3[] positions, normals;
        readonly Vector4[] tangents;
        readonly Vector2[] uvs;
        readonly Color[] colours;

        /// <summary>Initializes a new instance of the <see cref="PlacedMesh"/> class.</summary>
        /// <param name="mesh">The mesh. It must be readable, and is not changed.</param>
        /// <param name="place">From its space to the other.</param>
        internal PlacedMesh(Mesh mesh, Matrix4x4 place)
        {
            this.mesh = mesh;
            this.place = place;
            lean = place.inverse.transpose;
            mirrored = place.determinant < 0f;
            positions = mesh.vertices;
            uvs = mesh.uv;
            colours = mesh.colors;
            MeshDirections.Of(mesh, out normals, out tangents);
        }

        /// <summary>How many corners it has.</summary>
        internal int Count => positions.Length;

        /// <summary>How many sub-meshes.</summary>
        internal int Subs => mesh.subMeshCount;

        /// <summary>Whether it says where its texture lies.</summary>
        internal bool HasUvs => uvs.Length == positions.Length;

        /// <summary>Whether its corners have a colour of their own.</summary>
        internal bool HasColours => colours.Length == positions.Length;

        internal Vector3 Position(int i) => place.MultiplyPoint3x4(positions[i]);

        internal Vector3 Normal(int i) => lean.MultiplyVector(normals[i]).normalized;

        internal Vector4 Tangent(int i)
        {
            Vector4 own = i < tangents.Length ? tangents[i] : new Vector4(1f, 0f, 0f, 1f);
            Vector3 along = place.MultiplyVector(own).normalized;
            return new Vector4(along.x, along.y, along.z, mirrored ? -own.w : own.w);
        }

        internal Vector2 Uv(int i) => i < uvs.Length ? uvs[i] : Vector2.zero;

        internal Color Colour(int i) => i < colours.Length ? colours[i] : Color.white;

        /// <summary>One of its further sets of texture coordinates.</summary>
        /// <param name="channel">Which, from 1.</param>
        /// <returns>One for each corner, or none.</returns>
        internal List<Vector4> MoreUvs(int channel)
        {
            var read = new List<Vector4>();
            mesh.GetUVs(channel, read);
            return read;
        }

        /// <summary>The corners of a sub-mesh's triangles, three by three, in the order in which they face out in the other space.</summary>
        /// <param name="sub">The sub-mesh.</param>
        /// <returns>Their numbers. None if it is made of lines or points.</returns>
        internal int[] Triangles(int sub)
        {
            var at = MeshTriangles.Of(mesh, sub);
            if (!mirrored) return at;
            for (int i = 0; i + 2 < at.Length; i += 3)
                (at[i + 1], at[i + 2]) = (at[i + 2], at[i + 1]);
            return at;
        }
    }
}
