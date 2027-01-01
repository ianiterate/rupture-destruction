using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using Godot.NativeInterop;

namespace UnityEngine;

/// <summary>
/// Makes a Godot mesh of one sub-mesh, with only the points it uses. Its triangles are turned round: Unity winds them the
/// other way (see Vector3.cs). How hot each point is, for the glow, and where it lay at first go along as its first custom numbers.
/// </summary>
sealed class MeshMaker
{
    // What runs over every point is compiled for speed at its first use: a break asks for its meshes in one frame, and .NET would run them slowly until later.
    const MethodImplOptions Quick = MethodImplOptions.AggressiveOptimization;
    const float Nothing = 1e-12f;       // less than this has no way, or no area on the picture
    const Godot.Mesh.ArrayFormat FourNumbers = (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift);
    // As many as ever made meshes at the same time, each filled anew for each mesh: large pieces of memory asked for at every mesh are what makes a frame wait.
    static readonly ConcurrentStack<MeshMaker> spare = new();

    readonly SurfaceList list = new();

    // What is added now, and how many there are of each: the lists can be longer (see MeshValues).
    Vector3[] at, side;
    Color[] tint;
    Vector2[] uv;
    Vector4[] second, heat;                 // (its second texture coordinates, and its heat: empty without)
    int atCount, sideCount, tintCount, uvCount;
    int[] taken = Array.Empty<int>();       // which of its own points each point became, from 1 on; 0: none yet

    // What it has so far.
    int count, turned;                      // how many points, and corners of triangles
    bool laid, tinted, doubled, heated;     // whether any of it had a texture, colours, second coordinates, heat
    Godot.Vector3[] points = Array.Empty<Godot.Vector3>(), sides = Array.Empty<Godot.Vector3>(), along = Array.Empty<Godot.Vector3>(), up = Array.Empty<Godot.Vector3>();
    Godot.Vector2[] uvs = Array.Empty<Godot.Vector2>(), seconds = Array.Empty<Godot.Vector2>();
    Godot.Color[] tints = Array.Empty<Godot.Color>();
    float[] heats = Array.Empty<float>(), tangents = Array.Empty<float>(), weights = Array.Empty<float>();
    int[] corners = Array.Empty<int>(), bones = Array.Empty<int>();

    /// <summary>Adds a sub-mesh to an empty Godot mesh.</summary>
    /// <param name="into">The Godot mesh.</param>
    /// <param name="from">The mesh it is of.</param>
    /// <param name="sub">Which of its sub-meshes.</param>
    /// <param name="whole">It is made anew again and again: all points are taken as they are, which is quicker.</param>
    /// <param name="ownTangents">The tangents it was given go along as they are.</param>
    internal static void Fill(ArrayMesh into, Mesh from, int sub, bool whole, bool ownTangents = false)
    {
        if (from.Corners(sub).Count == 0) return;
        if (!spare.TryPop(out var own)) own = new MeshMaker();
        own.Begin();
        own.Add(from, sub, whole, ownTangents);
        own.End(into, false);
        spare.Push(own);
    }

    /// <summary>Adds sub-meshes of many meshes to a Godot mesh as one surface, each moved by a bone of its own.</summary>
    /// <param name="into">The Godot mesh.</param>
    /// <param name="parts">The meshes, which sub-mesh of each, and its bone.</param>
    internal static void Weld(ArrayMesh into, List<(Mesh mesh, int sub, int bone)> parts)
    {
        if (!spare.TryPop(out var own)) own = new MeshMaker();
        own.Begin();
        foreach (var (mesh, sub, bone) in parts)
        {
            int from = own.count;
            own.Add(mesh, sub, false, false);
            own.Hang(from, bone);
        }

        own.End(into, true);
        spare.Push(own);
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

    // Room for so many, and some more, so that a mesh that grows does not ask for it again each time. What was in it stays.
    static void Room<T>(ref T[] all, int count) { if (all.Length < count) Array.Resize(ref all, count + (count / 2)); }

    void Begin()
    {
        count = turned = 0;
        laid = tinted = doubled = heated = false;
    }

    [MethodImpl(Quick)]
    void Add(Mesh from, int sub, bool whole, bool ownTangents)
    {
        (at, atCount) = (from.Points.Kept, from.Points.Count);
        (side, sideCount) = (from.Sides.Kept, from.Sides.Count);
        (uv, uvCount) = (from.Places.Kept, from.Places.Count);
        (tint, tintCount) = (from.Tints.Kept, from.Tints.Count);
        second = from.More(1);
        heat = from.More(Rupture.HeatGlow.Channel);
        ReadOnlySpan<int> triangles = from.Corners(sub).Span;
        int start = count, first = turned, most = count + atCount;
        Room(ref points, most); Room(ref sides, most); Room(ref uvs, most); Room(ref tints, most); Room(ref seconds, most); Room(ref heats, most * 4); Room(ref tangents, most * 4);
        turned += triangles.Length;
        Room(ref corners, turned);
        laid |= uvCount > 0; tinted |= tintCount > 0; doubled |= second.Length > 0; heated |= heat.Length > 0;
        if (whole) for (int i = 0; i < atCount; i++) AddPoint(i);
        else { Room(ref taken, atCount); Array.Clear(taken, 0, atCount); }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            corners[first + i] = whole ? start + triangles[i] : Take(triangles[i]);
            corners[first + i + 1] = whole ? start + triangles[i + 2] : Take(triangles[i + 2]);
            corners[first + i + 2] = whole ? start + triangles[i + 1] : Take(triangles[i + 1]);
        }

        if (ownTangents) { laid = true; AsGiven(from.Ways.Span, start, whole); } else if (uvCount > 0) Tangents(start, first);
        else Array.Clear(tangents, start * 4, (count - start) * 4);
        at = side = null; tint = null; uv = null; second = heat = null;
    }

    // All points from this one on move with one bone.
    [MethodImpl(Quick)]
    void Hang(int from, int bone)
    {
        Room(ref bones, count * 4); Room(ref weights, count * 4);
        for (int k = from * 4; k < count * 4; k += 4)
        {
            bones[k] = bone; weights[k] = 1f;
            for (int i = 1; i < 4; i++) { bones[k + i] = 0; weights[k + i] = 0f; }
        }
    }

    // (In the order Godot has them in. What is in the list goes in and out through a second hold on it that is not on the heap: see SurfaceList.)
    void End(ArrayMesh into, bool hung)
    {
        list.Begin();
        list.Add(VariantUtils.CreateFromPackedVector3Array(points.AsSpan(0, count)));
        list.Add(VariantUtils.CreateFromPackedVector3Array(sides.AsSpan(0, count)));
        list.Add(laid ? VariantUtils.CreateFromPackedFloat32Array(tangents.AsSpan(0, count * 4)) : default);
        list.Add(tinted ? VariantUtils.CreateFromPackedColorArray(tints.AsSpan(0, count)) : default);
        list.Add(VariantUtils.CreateFromPackedVector2Array(uvs.AsSpan(0, count)));
        list.Add(doubled ? VariantUtils.CreateFromPackedVector2Array(seconds.AsSpan(0, count)) : default);
        list.Add(heated ? VariantUtils.CreateFromPackedFloat32Array(heats.AsSpan(0, count * 4)) : default);
        for (int custom = 1; custom < 4; custom++) list.Add(default);
        list.Add(hung ? VariantUtils.CreateFromPackedInt32Array(bones.AsSpan(0, count * 4)) : default);
        list.Add(hung ? VariantUtils.CreateFromPackedFloat32Array(weights.AsSpan(0, count * 4)) : default);
        list.Add(VariantUtils.CreateFromPackedInt32Array(corners.AsSpan(0, turned)));
        list.End(into, heated ? FourNumbers : 0);
    }

    [MethodImpl(Quick)]
    int Take(int corner)
    {
        if (taken[corner] > 0) return taken[corner] - 1;
        AddPoint(corner);
        taken[corner] = count;
        return count - 1;
    }

    [MethodImpl(Quick)]
    void AddPoint(int corner)
    {
        int k = count++;
        points[k] = at[corner].G;
        sides[k] = corner < sideCount ? side[corner].G : Godot.Vector3.Up;
        uvs[k] = corner < uvCount ? new Godot.Vector2(uv[corner].x, uv[corner].y) : default;
        tints[k] = corner < tintCount ? tint[corner].G : Colors.White;
        seconds[k] = corner < second.Length ? new Godot.Vector2(second[corner].x, second[corner].y) : default;
        Four(heats, k, corner < heat.Length ? heat[corner] : default);
    }

    [MethodImpl(Quick)]
    static void Four(float[] into, int k, Vector4 v)
    {
        into[k * 4] = v.x;
        into[(k * 4) + 1] = v.y;
        into[(k * 4) + 2] = v.z;
        into[(k * 4) + 3] = v.w;
    }

    [MethodImpl(Quick)]
    void AsGiven(ReadOnlySpan<Vector4> given, int start, bool whole)
    {
        Array.Clear(tangents, start * 4, (count - start) * 4);
        for (int i = 0; i < given.Length && i < atCount; i++)
        {
            int k = whole ? start + i : taken[i] - 1;
            if (k >= 0) Four(tangents, k, given[i]);
        }
    }

    // Which way the texture runs over each point from one on: what a normal map is read by. (Godot's second way runs up the picture.)
    [MethodImpl(Quick)]
    void Tangents(int start, int first)
    {
        Room(ref along, count); Room(ref up, count);
        Array.Clear(along, start, count - start); Array.Clear(up, start, count - start);
        for (int i = first; i < turned; i += 3) Spread(corners[i], corners[i + 1], corners[i + 2]);
        for (int i = start; i < count; i++)
        {
            var n = sides[i];
            var t = along[i] - n * n.Dot(along[i]);
            t = t.LengthSquared() > Nothing ? t.Normalized() : n.Cross(MathF.Abs(n.Y) < 0.9f ? Godot.Vector3.Up : Godot.Vector3.Right).Normalized();
            tangents[i * 4] = t.X;
            tangents[i * 4 + 1] = t.Y;
            tangents[i * 4 + 2] = t.Z;
            tangents[i * 4 + 3] = n.Cross(t).Dot(up[i]) < 0f ? -1f : 1f;
        }
    }

    // Gives the ways the texture runs over one triangle to its corners.
    [MethodImpl(Quick)]
    void Spread(int a, int b, int c)
    {
        Godot.Vector3 e = points[b] - points[a], f = points[c] - points[a];
        Godot.Vector2 s = uvs[b] - uvs[a], t = uvs[c] - uvs[a];
        float turn = s.X * t.Y - t.X * s.Y;
        if (MathF.Abs(turn) < Nothing) return;
        Godot.Vector3 across = (e * t.Y - f * s.Y) / turn, down = (f * s.X - e * t.X) / turn;
        foreach (int k in stackalloc[] { a, b, c }) { along[k] += across; up[k] -= down; }
    }

    /// <summary>A mesh of ours as one of Godot's, with what each part of it wears.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="looks">For each of its sub-meshes.</param>
    internal static ArrayMesh Whole(Mesh mesh, Material[] looks)
    {
        var drawn = new ArrayMesh { ResourceName = mesh.name };
        for (int sub = 0; sub < looks.Length; sub++)
        {
            int before = drawn.GetSurfaceCount();
            Fill(drawn, mesh, sub, false);
            if (drawn.GetSurfaceCount() > before) drawn.SurfaceSetMaterial(before, looks[sub]?.look);
        }

        return drawn;
    }
}
