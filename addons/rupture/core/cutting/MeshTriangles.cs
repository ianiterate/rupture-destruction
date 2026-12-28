// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The triangles of a mesh of any kind. A model imported with Keep Quads is made of quads, which are two triangles each.
    /// One with loose edges in it has sub-meshes of lines: those have no inside and are left out.
    /// </summary>
    static class MeshTriangles
    {
        /// <summary>Whether a sub-mesh has triangles.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="sub">The sub-mesh.</param>
        /// <returns>False if it is made of lines or points.</returns>
        internal static bool Has(Mesh mesh, int sub) => mesh.GetTopology(sub) is MeshTopology.Triangles or MeshTopology.Quads;

        /// <summary>The triangles of a sub-mesh.</summary>
        /// <param name="mesh">The mesh. It must be readable.</param>
        /// <param name="sub">The sub-mesh.</param>
        /// <returns>The numbers of their corners, three by three.</returns>
        internal static int[] Of(Mesh mesh, int sub) => Has(mesh, sub) ? mesh.GetTriangles(sub) : System.Array.Empty<int>();

        /// <summary>The triangles of all sub-meshes together.</summary>
        /// <param name="mesh">The mesh. It must be readable.</param>
        /// <returns>The numbers of their corners, three by three.</returns>
        internal static int[] Of(Mesh mesh)
        {
            var all = new List<int>();
            for (int sub = 0; sub < mesh.subMeshCount; sub++) all.AddRange(Of(mesh, sub));
            return all.ToArray();
        }
    }
}
