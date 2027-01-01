using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>Reads one of Godot's meshes as plain lists, each surface a sub-mesh, its triangles turned round.</summary>
static class MeshReader
{
    /// <summary>The mesh. A surface that is not made of triangles is an empty sub-mesh.</summary>
    internal static Mesh Read(Godot.Mesh from, string name)
    {
        var points = new List<Vector3>();
        var sides = new List<Vector3>();
        List<Vector2> uvs = new(), seconds = new();
        var tints = new List<Color>();
        var mesh = new Mesh { name = name };
        for (int sub = 0; sub < from.GetSurfaceCount(); sub++)
        {
            using var held = new Still<Godot.Collections.Array>(from.SurfaceGetArrays(sub));
            var arrays = held.It;
            var at = arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            var side = arrays[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
            var uv = arrays[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array();
            var second = arrays[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
            var tint = arrays[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
            // (Once one surface has colours, those before it are white.)
            if (tint.Length > 0) while (tints.Count < points.Count) tints.Add(Color.white);
            if (second.Length > 0) while (seconds.Count < points.Count) seconds.Add(default);
            bool twice = second.Length > 0 || seconds.Count > 0;
            bool coloured = tint.Length > 0 || tints.Count > 0;
            mesh.SetTriangles(HasTriangles(from, sub) ? Corners(arrays[(int)Godot.Mesh.ArrayType.Index].AsInt32Array(), at.Length, points.Count) : System.Array.Empty<int>(), sub);
            for (int i = 0; i < at.Length; i++)
            {
                points.Add(Vector3.From(at[i]));
                sides.Add(i < side.Length ? Vector3.From(side[i]) : Vector3.up);
                uvs.Add(i < uv.Length ? new Vector2(uv[i].X, uv[i].Y) : default);
                if (twice) seconds.Add(i < second.Length ? new Vector2(second[i].X, second[i].Y) : default);
                if (coloured) tints.Add(i < tint.Length ? new Color(tint[i].R, tint[i].G, tint[i].B, tint[i].A) : Color.white);
            }
        }

        mesh.SetVertices(points);
        mesh.SetNormals(sides);
        mesh.SetUVs(0, uvs);
        if (seconds.Count > 0) mesh.SetUVs(1, seconds);
        mesh.SetColors(tints);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>How many triangles one of its surfaces has.</summary>
    internal static int Triangles(Godot.Mesh mesh, int sub)
    {
        if (!HasTriangles(mesh, sub)) return 0;
        if (mesh is ArrayMesh own) return (own.SurfaceGetArrayIndexLen(sub) is var corners and > 0 ? corners : own.SurfaceGetArrayLen(sub)) / 3;
        using var held = new Still<Godot.Collections.Array>(mesh.SurfaceGetArrays(sub));
        var arrays = held.It;
        int indices = arrays[(int)Godot.Mesh.ArrayType.Index].AsInt32Array().Length;
        return (indices > 0 ? indices : arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array().Length) / 3;
    }

    static bool HasTriangles(Godot.Mesh mesh, int sub) => mesh is not ArrayMesh own || own.SurfaceGetPrimitiveType(sub) == Godot.Mesh.PrimitiveType.Triangles;

    // The corners of its triangles, counted on from the points that are there already. None given: every three points are one.
    static int[] Corners(int[] given, int points, int first)
    {
        bool all = given.Length == 0;
        var corners = new int[all ? points / 3 * 3 : given.Length];
        for (int i = 0; i < corners.Length; i += 3)
        {
            corners[i] = first + At(i);
            corners[i + 1] = first + At(i + 2);
            corners[i + 2] = first + At(i + 1);
        }

        return corners;

        int At(int i) => all ? i : given[i];
    }
}
