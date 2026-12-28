#if TOOLS
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>One mesh of many parts, each in a colour of its own.</summary>
sealed class PaintedMesh
{
    readonly List<Vector3> points = new(), sides = new();
    readonly List<Color> tints = new();

    /// <summary>Adds some triangles of a mesh. (Turned round: Godot's front is the other side.)</summary>
    /// <param name="at">The mesh's points.</param>
    /// <param name="side">Their normals.</param>
    /// <param name="corners">The triangles; null for none.</param>
    /// <param name="place">Where the mesh stands.</param>
    /// <param name="tint">Their colour.</param>
    internal void Add(UnityEngine.Vector3[] at, UnityEngine.Vector3[] side, int[] corners, UnityEngine.Matrix4x4 place, Color tint)
    {
        for (int i = 0; i < (corners?.Length ?? 0); i += 3) { Corner(corners[i]); Corner(corners[i + 2]); Corner(corners[i + 1]); }

        void Corner(int c)
        {
            points.Add(place.MultiplyPoint3x4(at[c]).G);
            sides.Add(place.MultiplyVector(side[c]).G);
            tints.Add(tint with { A = 1f });
        }
    }

    /// <summary>The mesh; null when nothing was added.</summary>
    internal ArrayMesh Made()
    {
        if (points.Count == 0) return null;
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = sides.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = tints.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
#endif
