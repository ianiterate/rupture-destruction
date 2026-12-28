#if TOOLS
using System;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>What the inspector says of how an object will break, without cutting it: how many pieces, and about how large.</summary>
sealed class ObjectWords
{
    Mesh measured;
    Vector3 size;
    float volume;

    /// <summary>In a line: how many pieces an object breaks into, and about how large.</summary>
    internal string Of(RuptureObject one)
    {
        if (ObjectBody.Of(one) is not { } body) return "";
        var style = one.PatternInUse;
        if (!PatternRules.UsesCount(style.pattern)) return $"{style.pattern}: the pattern places its own cuts";
        if (style.SizedByCell) return OfCells(one, body.Meshes[0]);
        int pieces = Math.Max(1, one.Asks<BreakableObject>().pieces);
        Measure(body.Meshes[0]);
        if (volume <= 0f) return $"{pieces} pieces";
        float across = MathF.Cbrt(volume / pieces);
        return across >= 1f ? $"{pieces} pieces, about {across:0.0} m across" : $"{pieces} pieces, about {across * 100f:0} cm across";
    }

    void Measure(MeshInstance3D mesh)
    {
        var now = mesh.GlobalBasis.Scale.Abs();
        if (measured == mesh.Mesh && size == now) return;
        (measured, size) = (mesh.Mesh, now);
        volume = MeshSlicer.Volume(UnityEngine.MeshReader.Read(mesh.Mesh, mesh.Name)) * now.X * now.Y * now.Z;
    }

    /// <summary>The box a honeycomb is laid in, at real size in the space of the mesh, and how it is laid.</summary>
    internal static (UnityEngine.Bounds bounds, FractureSettings settings) Cells(RuptureObject one, MeshInstance3D mesh)
    {
        var box = mesh.Mesh.GetAabb();
        var size = mesh.GlobalBasis.Scale;
        var bounds = new UnityEngine.Bounds(UnityEngine.Vector3.From(box.GetCenter() * size), UnityEngine.Vector3.From(box.Size * size.Abs()));
        return (bounds, one.PatternInUse.ToSettings(bounds));
    }

    static string OfCells(RuptureObject one, MeshInstance3D mesh)
    {
        var (bounds, settings) = Cells(one, mesh);
        float side = Fracture.HexagonSide(bounds, settings);
        string size = side >= 1f ? $"{side:0.00} m" : $"{side * 100f:0.#} cm";
        return $"About {Fracture.HexagonCount(bounds, settings)} cells, {size} a side{(side > settings.cellSize * 1.0001f ? " (as small as they can be)" : "")}";
    }
}
#endif
