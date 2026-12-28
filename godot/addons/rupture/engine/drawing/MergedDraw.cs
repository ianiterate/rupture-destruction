using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked;

/// <summary>
/// Draws parts of many shapes in one call for each material. The mesh that is drawn has no shape: it is a bunch of loose
/// triangles, and the shader looks up in the pool where their corners are.
/// </summary>
sealed class MergedDraw : IDisposable
{
    readonly MergedShapes pool;
    readonly Dictionary<int, MergedGroup> groups = new();

    // (onCard: whether the graphics card puts them together. Here it always does, and so it does not matter how seldom they change.)
    internal MergedDraw(MergedShapes pool, bool onCard, bool changesSeldom = false) => this.pool = pool;

    /// <summary>Whether the graphics card puts them together.</summary>
    internal bool OnCard { get; } = true;

    /// <summary>Starts a new gathering.</summary>
    internal void Begin()
    {
        foreach (var group in groups.Values) group.Begin();
    }

    internal void Add(MergedPart part, int material, bool shadow, Matrix4x4 place)
    {
        int key = (material << 1) | (shadow ? 1 : 0);
        if (!groups.TryGetValue(key, out var group)) groups[key] = group = new MergedGroup();
        group.Add(part, place);
    }

    /// <summary>All is gathered.</summary>
    internal void End()
    {
        foreach (var group in groups.Values) group.End();
    }

    /// <summary>Hands what was gathered to the graphics card, if it is not what is there already, and says how many draws that is.</summary>
    internal int Draw(Material[] materials, ShadowCastingMode shadows, int layer)
    {
        int calls = 0;
        foreach (var (key, group) in groups)
        {
            group.Draw(materials[key >> 1], pool, (key & 1) != 0 && shadows != ShadowCastingMode.Off);
            calls += group.Calls;
        }

        return calls;
    }

    /// <summary>How many corners were drawn in a material.</summary>
    internal int IndicesOf(int material)
    {
        int n = 0;
        foreach (var (key, group) in groups) if (key >> 1 == material) n += group.Corners;
        return n;
    }

    public void Dispose()
    {
        foreach (var group in groups.Values) group.Free();
        groups.Clear();
    }
}
