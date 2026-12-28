using System.Collections.Generic;

namespace UnityEngine;

/// <summary>Gathers parts of several meshes into one list of points, each part where it goes.</summary>
sealed class MeshWelder
{
    internal readonly List<Vector3> points = new(), sides = new();
    internal readonly List<Vector2> uvs = new();
    readonly List<int> corners = new();
    readonly Dictionary<int, int> taken = new();        // of the part that is being added: its points that are in already
    readonly bool placed;

    /// <summary>Initializes a new instance of the <see cref="MeshWelder"/> class.</summary>
    /// <param name="placed">Whether each part is moved to its place; if not they stay as they were modelled.</param>
    internal MeshWelder(bool placed) => this.placed = placed;

    internal void Add(CombineInstance part)
    {
        var from = part.mesh;
        var place = placed ? part.transform : Matrix4x4.identity;
        var turn = place.inverse.transpose;
        // (A mirrored part is wound the other way round.)
        int second = place.determinant < 0f ? 2 : 1;
        var of = from.GetTriangles(part.subMeshIndex);
        Vector3[] at = from.vertices, side = from.normals;
        var uv = from.uv;
        taken.Clear();
        for (int i = 0; i < of.Length; i += 3)
        {
            corners.Add(Take(of[i]));
            corners.Add(Take(of[i + second]));
            corners.Add(Take(of[i + 3 - second]));
        }

        int Take(int corner)
        {
            if (taken.TryGetValue(corner, out int k)) return k;
            taken[corner] = k = points.Count;
            var n = corner < side.Length ? side[corner] : Vector3.up;
            points.Add(placed ? place.MultiplyPoint3x4(at[corner]) : at[corner]);
            sides.Add(placed ? turn.MultiplyVector(n).normalized : n);
            uvs.Add(corner < uv.Length ? uv[corner] : default);
            return k;
        }
    }

    /// <summary>The triangles of what was added since the last time.</summary>
    internal int[] TakeCorners()
    {
        var all = corners.ToArray();
        corners.Clear();
        return all;
    }
}
