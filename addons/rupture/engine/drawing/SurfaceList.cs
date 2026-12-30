using Godot;
using Godot.NativeInterop;

namespace UnityEngine;

/// <summary>
/// What a surface of a Godot mesh is made of, on its way to Godot. When a list of Godot's is let go of in C#, Godot 4.8 writes to where that
/// list was, and the garbage collector may just have moved it: now and then a game that makes many meshes on many threads ended there. So the
/// lists here are made once and never let go of, and what is in them goes in and out through a hold on the stack, which nothing moves.
/// </summary>
#pragma warning disable CA1001 // Its lists are never let go of: that is what it is for.
sealed class SurfaceList
#pragma warning restore CA1001
{
    readonly Godot.Collections.Array list = new();
    readonly Godot.Collections.Array<Godot.Collections.Array> shapes = new();
    readonly Godot.Collections.Dictionary levels = new();

    /// <summary>A new surface: nothing is in it yet.</summary>
    internal void Begin() => Empty();

    /// <summary>The next of its lists, in the order of <see cref="Godot.Mesh.ArrayType"/>.</summary>
    /// <param name="value">What is in it, which is let go of here. Nothing: the surface has none of these.</param>
    internal void Add(godot_variant value)
    {
        using var held = VariantUtils.CreateFromArray(list);
        var hold = VariantUtils.ConvertToNativeArray(held);
        NativeFuncs.godotsharp_array_add(ref hold, value);
        hold.Dispose();
        value.Dispose();
    }

    /// <summary>Adds the surface to a mesh.</summary>
    /// <param name="into">The mesh.</param>
    /// <param name="flags">How it is laid out.</param>
    internal void End(ArrayMesh into, Godot.Mesh.ArrayFormat flags)
    {
        into.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, list, shapes, levels, flags);
        Empty();
    }

    void Empty()
    {
        using var held = VariantUtils.CreateFromArray(list);
        var hold = VariantUtils.ConvertToNativeArray(held);
        NativeFuncs.godotsharp_array_resize(ref hold, 0);
        hold.Dispose();
    }
}
