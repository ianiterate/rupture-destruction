// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>What the meshes of rubble are made of, read once: Unity hands out a copy at every look, too slow for the middle of a collapse.</summary>
    static class RubbleGeometry
    {
        /// <summary>The points of a mesh, and which of them each of its sub-meshes uses.</summary>
        internal sealed class Drawn
        {
            public Vector3[] points, normals;
            public Vector4[] tangents;
            public Vector2[] uvs;
            public int[][] triangles;       // per sub-mesh
            public int[] first, count;      // per sub-mesh, the run of points it uses
        }

        static readonly Dictionary<Mesh, Drawn> drawn = new();
        static readonly Dictionary<Mesh, (Vector3[] points, int[] triangles)> solid = new();

        /// <summary>How many meshes are held (for the tests).</summary>
        internal static int Held => drawn.Count + solid.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() { drawn.Clear(); solid.Clear(); }

        /// <summary>Reads a mesh ahead of time.</summary>
        /// <param name="mesh">The mesh. One that is not readable is left out.</param>
        internal static void Preload(Mesh mesh)
        {
            if (mesh) TryGet(mesh, out _);
        }

        /// <summary>Lets go of a mesh that is no longer used.</summary>
        /// <param name="mesh">The mesh.</param>
        internal static void Forget(Mesh mesh)
        {
            if (ReferenceEquals(mesh, null)) return;
            drawn.Remove(mesh);
            solid.Remove(mesh);
        }

        /// <summary>A mesh as it is drawn.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="found">Its points and triangles.</param>
        /// <returns>False if it is not readable.</returns>
        internal static bool TryGet(Mesh mesh, out Drawn found)
        {
            if (drawn.TryGetValue(mesh, out found)) return true;
            if (!mesh.isReadable) return false;
            drawn[mesh] = found = Read(mesh);
            return true;
        }

        /// <summary>A hull.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="points">Its corners.</param>
        /// <param name="triangles">Its triangles.</param>
        /// <returns>False if it is not readable.</returns>
        internal static bool TryGetSolid(Mesh mesh, out Vector3[] points, out int[] triangles)
        {
            if (!solid.TryGetValue(mesh, out var found))
            {
                points = null; triangles = null;
                if (!mesh.isReadable) return false;
                solid[mesh] = found = (mesh.vertices, mesh.triangles);
            }
            (points, triangles) = found;
            return true;
        }

        static Drawn Read(Mesh mesh)
        {
            int subs = mesh.subMeshCount;
            var read = new Drawn
            {
                points = mesh.vertices, normals = mesh.normals, tangents = mesh.tangents, uvs = mesh.uv,
                triangles = new int[subs][], first = new int[subs], count = new int[subs],
            };
            for (int s = 0; s < subs; s++)
            {
                read.triangles[s] = MeshTriangles.Of(mesh, s);
                // The run of points a sub-mesh uses (found from its triangles: descriptors are not always filled in).
                int low = int.MaxValue, high = -1;
                foreach (int i in read.triangles[s]) { low = Mathf.Min(low, i); high = Mathf.Max(high, i); }
                read.first[s] = high < 0 ? 0 : low; read.count[s] = high < 0 ? 0 : high - low + 1;
            }
            return read;
        }
    }
}
