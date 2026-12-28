using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Rupture.Bake;

/// <summary>Tells meshes that are alike by what is in them, so that a building cuts them once. (In Godot every part tends to have a box of its own, of the same size as the next.)</summary>
static class MeshLikeness
{
    const ulong Start = 14695981039346656037, Prime = 1099511628211;      // (FNV-1a)

    /// <summary>A number that is the same for meshes with the same points, sides, textures and triangles.</summary>
    /// <param name="mesh">The mesh.</param>
    internal static ulong Of(Mesh mesh)
    {
        ulong sum = Start;
        Add(mesh.vertices);
        Add(mesh.normals);
        Add(mesh.uv);
        Add(mesh.colors);
        for (int sub = 0; sub < mesh.subMeshCount; sub++) Add(mesh.GetTriangles(sub));
        return sum;

        void Add<T>(T[] of)
            where T : struct
        {
            sum = (sum ^ (ulong)of.Length) * Prime;
            foreach (int word in MemoryMarshal.Cast<T, int>(of.AsSpan())) sum = (sum ^ (uint)word) * Prime;
        }
    }
}
