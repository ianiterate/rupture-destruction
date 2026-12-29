using System;
using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>
/// Makes a Godot mesh of one sub-mesh, with only the points it uses. Its triangles are turned round: Unity winds them the
/// other way (see Vector3.cs). How hot each point is, for the glow, and where it lay at first go along as its first custom numbers.
/// </summary>
sealed class MeshMaker
{
    const float Nothing = 1e-12f;       // less than this has no way, or no area on the picture
    const Godot.Mesh.ArrayFormat FourNumbers = (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift);
    readonly Vector3[] at, side;
    readonly Color[] tint;
    readonly Vector2[] uv;
    readonly Vector4[] second, heat;        // (its second texture coordinates, and its heat: empty without)
    readonly Dictionary<int, int> taken = new();
    readonly List<Godot.Vector3> points = new(), sides = new();
    readonly List<Godot.Vector2> uvs = new(), seconds = new();
    readonly List<float> heats = new();
    readonly List<Godot.Color> tints = new();

    MeshMaker(Mesh from)
    {
        at = from.vertices;
        side = from.normals;
        uv = from.uv;
        tint = from.colors;
        second = from.More(1);
        heat = from.More(Rupture.HeatGlow.Channel);
    }

    /// <summary>Adds a sub-mesh to an empty Godot mesh.</summary>
    /// <param name="into">The Godot mesh.</param>
    /// <param name="from">The mesh it is of.</param>
    /// <param name="sub">Which of its sub-meshes.</param>
    /// <param name="whole">It is made anew again and again: all points are taken as they are, which is quicker.</param>
    /// <param name="ownTangents">The tangents it was given go along as they are.</param>
    internal static void Fill(ArrayMesh into, Mesh from, int sub, bool whole, bool ownTangents = false)
    {
        var triangles = from.GetTriangles(sub);
        if (triangles.Length > 0) new MeshMaker(from).Fill(into, triangles, whole, ownTangents ? from.tangents : null);
    }

    /// <summary>Some triangles of a Godot mesh are drawn no more: all their corners are its first one. The rest of it is left as it is.</summary>
    /// <param name="made">The mesh, of one surface.</param>
    /// <param name="start">Their first corner number,</param>
    /// <param name="count">and how many of those.</param>
    internal static void Blank(ArrayMesh made, int start, int count)
    {
        if (made.GetSurfaceCount() == 0) return;
        int wide = made.SurfaceGetArrayLen(0) <= ushort.MaxValue + 1 ? sizeof(ushort) : sizeof(int);
        RenderingServer.MeshSurfaceUpdateIndexRegion(made.GetRid(), 0, start * wide, new byte[count * wide]);
    }

    void Fill(ArrayMesh into, int[] triangles, bool whole, Vector4[] given)
    {
        if (whole) for (int i = 0; i < at.Length; i++) Add(i);
        var corners = new int[triangles.Length];
        for (int i = 0; i < corners.Length; i += 3)
        {
            corners[i] = whole ? triangles[i] : Take(triangles[i]);
            corners[i + 1] = whole ? triangles[i + 2] : Take(triangles[i + 2]);
            corners[i + 2] = whole ? triangles[i + 1] : Take(triangles[i + 1]);
        }

        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Normal] = sides.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = uvs.ToArray();
        if (given is not null) arrays[(int)Godot.Mesh.ArrayType.Tangent] = AsGiven(given);
        else if (uv.Length > 0) arrays[(int)Godot.Mesh.ArrayType.Tangent] = Tangents(corners);
        if (tints.Count > 0) arrays[(int)Godot.Mesh.ArrayType.Color] = tints.ToArray();
        if (seconds.Count > 0) arrays[(int)Godot.Mesh.ArrayType.TexUV2] = seconds.ToArray();
        if (heats.Count > 0) arrays[(int)Godot.Mesh.ArrayType.Custom0] = heats.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Index] = corners;
        into.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, null, null, heats.Count > 0 ? FourNumbers : 0);
    }

    int Take(int corner)
    {
        if (taken.TryGetValue(corner, out int k)) return k;
        taken[corner] = k = points.Count;
        Add(corner);
        return k;
    }

    void Add(int corner)
    {
        points.Add(at[corner].G);
        sides.Add(corner < side.Length ? side[corner].G : Godot.Vector3.Up);
        uvs.Add(corner < uv.Length ? new Godot.Vector2(uv[corner].x, uv[corner].y) : default);
        if (corner < tint.Length) tints.Add(tint[corner].G);
        if (second.Length > 0) seconds.Add(new Godot.Vector2(second[corner].x, second[corner].y));
        if (heat.Length == 0) return;
        var own = heat[corner];
        heats.Add(own.x); heats.Add(own.y); heats.Add(own.z); heats.Add(own.w);
    }

    float[] AsGiven(Vector4[] given)
    {
        var tangents = new float[points.Count * 4];
        for (int i = 0; i < given.Length; i++)
        {
            int k = i;
            if (taken.Count > 0 && !taken.TryGetValue(i, out k)) continue;
            tangents[k * 4] = given[i].x;
            tangents[(k * 4) + 1] = given[i].y;
            tangents[(k * 4) + 2] = given[i].z;
            tangents[(k * 4) + 3] = given[i].w;
        }

        return tangents;
    }

    // Which way the texture runs over each corner: what a normal map is read by. (Godot's second way runs up the picture.)
    float[] Tangents(int[] corners)
    {
        var along = new Godot.Vector3[points.Count];
        var up = new Godot.Vector3[points.Count];
        for (int i = 0; i < corners.Length; i += 3) Spread(corners[i], corners[i + 1], corners[i + 2], along, up);
        var tangents = new float[points.Count * 4];
        for (int i = 0; i < points.Count; i++)
        {
            var n = sides[i];
            var t = along[i] - n * n.Dot(along[i]);
            t = t.LengthSquared() > Nothing ? t.Normalized() : n.Cross(MathF.Abs(n.Y) < 0.9f ? Godot.Vector3.Up : Godot.Vector3.Right).Normalized();
            tangents[i * 4] = t.X;
            tangents[i * 4 + 1] = t.Y;
            tangents[i * 4 + 2] = t.Z;
            tangents[i * 4 + 3] = n.Cross(t).Dot(up[i]) < 0f ? -1f : 1f;
        }

        return tangents;
    }

    // Gives the ways the texture runs over one triangle to its corners.
    void Spread(int a, int b, int c, Godot.Vector3[] along, Godot.Vector3[] up)
    {
        Godot.Vector3 e = points[b] - points[a], f = points[c] - points[a];
        Godot.Vector2 s = uvs[b] - uvs[a], t = uvs[c] - uvs[a];
        float turn = s.X * t.Y - t.X * s.Y;
        if (MathF.Abs(turn) < Nothing) return;
        Godot.Vector3 across = (e * t.Y - f * s.Y) / turn, down = (f * s.X - e * t.X) / turn;
        foreach (int k in stackalloc[] { a, b, c }) { along[k] += across; up[k] -= down; }
    }
}
