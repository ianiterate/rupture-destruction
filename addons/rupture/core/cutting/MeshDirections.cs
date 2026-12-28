// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The ways a mesh's surface looks at each of its corners, also of a mesh that does not say.</summary>
    static class MeshDirections
    {
        /// <summary>Reads a mesh's normals and tangents, and works out those it does not have.</summary>
        /// <param name="mesh">The mesh. It must be readable, and is not changed.</param>
        /// <param name="normals">One for each corner.</param>
        /// <param name="tangents">One for each corner, or fewer if the mesh has no texture coordinates to work them out from.</param>
        internal static void Of(Mesh mesh, out Vector3[] normals, out Vector4[] tangents)
        {
            normals = mesh.normals;
            tangents = mesh.tangents;
            int corners = mesh.vertexCount;
            bool laidOut = mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0);
            if (normals.Length == corners && (tangents.Length == corners || !laidOut)) return;
            // (Off a copy: the mesh itself is not ours to change.)
            var copy = Object.Instantiate(mesh);
            if (normals.Length != corners) copy.RecalculateNormals();
            if (laidOut) copy.RecalculateTangents();
            normals = copy.normals;
            tangents = copy.tangents;
            Disposal.Destroy(copy);
        }
    }
}
