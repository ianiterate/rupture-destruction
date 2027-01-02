using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked;

/// <summary>How the Unity version draws loose pieces in a browser, which has no compute shaders: a shader of the game's own places them. A C# game in Godot does not run in a browser.</summary>
#pragma warning disable CA1822     // (They need nothing of the object here, and in the Unity version they do.)
sealed class PlacedDraw : IDisposable
{
    internal const int MostCorners = 0;

    internal PlacedDraw(MergedShapes shapes) => _ = shapes;

    internal void Begin()
    {
        // (Nothing is drawn this way.)
    }

    internal void Add(MergedPart part, long thing, long key, int material, bool shadow, Matrix4x4 place) => _ = (part, thing, key, material, shadow, place);

    internal void End()
    {
        // (Nothing is drawn this way.)
    }

    internal int Draw(Material[] materials, ShadowCastingMode shadows, int layer) => 0;

    internal int IndicesOf(int material) => 0;

    public void Dispose()
    {
        // (It holds nothing.)
    }
}
#pragma warning restore CA1822

/// <summary>Where such a shader looks up the places of the pieces: there is none.</summary>
static class PlacedTable
{
    internal static bool IsPossible => false;

    internal static bool IsReadBy(Material material) => false;
}
