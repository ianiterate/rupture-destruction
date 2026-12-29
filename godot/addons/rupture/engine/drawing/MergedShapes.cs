using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using UnityEngine;
using RS = Godot.RenderingServer;

namespace Rupture.Baked;

/// <summary>One part of a mesh in the pool: where its corners begin, how many there are, and a ball round them.</summary>
struct MergedPart
{
    public int first, indexCount;
    public UnityEngine.Vector3 middle;
    public float radius;

    /// <summary>(In the picture every triangle has corners of its own.)</summary>
    public readonly int vertexCount => indexCount;
}

/// <summary>
/// The corners of all shapes of a bake in one picture on the graphics card, triangle after triangle: two dots for each
/// corner (place and u, normal and v). It is filled once, before the first blow. Where a material of the building shows
/// vertex colours, a second picture has those, four bytes for each corner; other buildings pay nothing for it.
/// </summary>
sealed class MergedShapes : IDisposable
{
    internal const int Wide = 4096;     // dots: even, so that a corner stays on one row
    const int DotNumbers = 4;           // in a dot
    const int ColourBytes = 4;
    const int CornerNumbers = 2 * DotNumbers;
    readonly Dictionary<(UnityEngine.Mesh, int), MergedPart> parts = new();
    internal Rid Picture { get; }
    internal Rid Tints { get; }
    internal int users;

    internal MergedShapes(BakedStructure s)
    {
        var dots = new List<float>();
        var tints = Array.Exists(s.materials, m => m is { ShowsVertexColours: true }) ? new List<byte>() : null;       // (null: no material shows any)
        foreach (var shape in s.shapes) { Take(shape.whole, dots, tints); Take(shape.pieceMesh, dots, tints); Take(shape.smallerMesh, dots, tints); }
        if (s.decorations != null) foreach (var d in s.decorations) Take(d.mesh, dots, tints);
        int high = Math.Max(1, (dots.Count / DotNumbers + Wide - 1) / Wide);
        var bytes = new byte[Wide * high * DotNumbers * sizeof(float)];
        MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(dots)).CopyTo(bytes);
        using var image = Image.CreateFromData(Wide, high, false, Image.Format.Rgbaf, bytes);
        Picture = RS.Texture2DCreate(image);
        if (tints == null) return;
        var colours = new byte[Wide * Math.Max(1, (tints.Count / ColourBytes + Wide - 1) / Wide) * ColourBytes];
        tints.CopyTo(colours);
        using var tinted = Image.CreateFromData(Wide, colours.Length / (Wide * ColourBytes), false, Image.Format.Rgba8, colours);
        Tints = RS.Texture2DCreate(tinted);
    }

    void Take(UnityEngine.Mesh mesh, List<float> into, List<byte> tints)
    {
        if (!mesh) return;
        var p = mesh.vertices; var n = mesh.normals; var u = mesh.uv; var tint = mesh.colors;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            if (parts.ContainsKey((mesh, sub))) continue;
            var corners = mesh.GetTriangles(sub);
            if (corners.Length == 0) continue;
            var part = new MergedPart { first = into.Count / CornerNumbers, indexCount = corners.Length };
            var box = new Bounds(p[corners[0]], UnityEngine.Vector3.zero);
            for (int i = 0; i < corners.Length; i += 3) { Corner(corners[i]); Corner(corners[i + 2]); Corner(corners[i + 1]); }
            part.middle = box.center; part.radius = box.extents.magnitude;
            parts[(mesh, sub)] = part;

            void Corner(int c)
            {
                var at = p[c]; var side = c < n.Length ? n[c] : UnityEngine.Vector3.up; var uv = c < u.Length ? u[c] : default;
                box.Encapsulate(at);
                into.Add(at.x); into.Add(at.y); into.Add(at.z); into.Add(uv.x);
                into.Add(side.x); into.Add(side.y); into.Add(side.z); into.Add(uv.y);
                if (tints != null) Tint(tints, c < tint.Length ? tint[c] : UnityEngine.Color.white);
            }
        }
    }

    static void Tint(List<byte> tints, UnityEngine.Color c)
    {
        var four = VertexColours.InBytes(c);
        tints.Add(four.r); tints.Add(four.g); tints.Add(four.b); tints.Add(four.a);
    }

    internal MergedPart Find(long key, UnityEngine.Mesh mesh, int sub) => mesh && parts.TryGetValue((mesh, sub), out var p) ? p : default;

    public void Dispose()
    {
        RS.FreeRid(Picture);
        if (Tints.IsValid) RS.FreeRid(Tints);
    }
}
