using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

/// <summary>Vertex colours in four bytes a corner. Godot's own meshes hold them so whatever they are given; here they are for our files and the merged drawing.</summary>
static class VertexColours
{
    // (A little over 1 is a rounding of the cut.)
    const float Brightest = 1.01f;

    /// <summary>Gives a mesh its colours.</summary>
    internal static void Set(Mesh mesh, List<Color> colours) => mesh.SetColors(colours);

    /// <summary>Gives a mesh its colours.</summary>
    internal static void Set(Mesh mesh, Color[] colours) => mesh.SetColors(colours);

    /// <summary>Whether a colour is brighter than four bytes can say.</summary>
    internal static bool TooBright(Color colour) => colour.r > Brightest || colour.g > Brightest || colour.b > Brightest || colour.a > Brightest;

    /// <summary>A colour in four bytes, each the nearest there is.</summary>
    internal static (byte r, byte g, byte b, byte a) InBytes(Color colour) => (InByte(colour.r), InByte(colour.g), InByte(colour.b), InByte(colour.a));

    static byte InByte(float part) => (byte)((Mathf.Clamp01(part) * 255f) + 0.5f);
}
