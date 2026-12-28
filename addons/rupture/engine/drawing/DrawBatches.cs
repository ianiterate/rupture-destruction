using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked;

/// <summary>What is loose or opened up: one draw for each mesh part, material and shadow.</summary>
sealed class DrawBatches
{
    // Everything of one mesh part in one material. (Without `many`: its material is not there, so nothing is drawn.)
    readonly record struct Batch(Many many, int material, int corners);

    readonly Dictionary<long, Batch> batches = new();
    bool changed;

    // (Nothing in the shared code ends these, since in Unity they hold nothing. So they go when the building that drew with them has.)
    ~DrawBatches()
    {
        foreach (var batch in batches.Values) batch.many?.Drop();
    }

    /// <summary>How many draws were for one thing in a call of its own: in Godot none is.</summary>
    internal int Singles { get; }

    internal void Clear()
    {
        changed = true;
        foreach (var batch in batches.Values) batch.many?.Clear();
    }

    internal void Add(long key, Mesh mesh, int sub, int material, bool shadow, Material[] materials, Matrix4x4 matrix)
    {
        changed = true;
        if (!batches.TryGetValue(key, out var batch))
        {
            bool drawn = mesh && material >= 0 && materials[material];
            batches[key] = batch = new Batch(drawn ? new Many(mesh.Of(sub), materials[material], shadow) : null, material, drawn ? mesh.GetTriangles(sub).Length : 0);
        }

        batch.many?.Add(matrix);
    }

    /// <summary>Hands to the graphics card what was gathered since the last time, and says how many draws there are.</summary>
    internal int Submit(Material[] materials, ShadowCastingMode shadows, int layer, bool bothWays = false, Matrix4x4 speck = default)
    {
        int calls = 0;
        foreach (var (many, _, _) in batches.Values)
        {
            if (many is null) continue;
            if (changed) many.Send();
            if (many.Count > 0) calls++;
        }

        changed = false;
        return calls;
    }

    /// <summary>How many corners were drawn in a material.</summary>
    internal int IndicesOf(int material)
    {
        int n = 0;
        foreach (var batch in batches.Values) if (batch.material == material && batch.many is not null) n += batch.many.Count * batch.corners;
        return n;
    }
}
