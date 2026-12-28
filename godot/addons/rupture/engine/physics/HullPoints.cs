using System;
using System.Collections.Generic;

namespace UnityEngine;

/// <summary>The points a hull is worked out from. Jolt makes no hull of more than 256 corners: a mesh with many points gives those that reach farthest.</summary>
static class HullPoints
{
    const int Most = 200;

    static readonly Godot.Vector3[] ways = Ways();

    /// <summary>The points of a mesh, or enough of them for its hull.</summary>
    /// <param name="points">Its points.</param>
    internal static Godot.Vector3[] Of(Vector3[] points)
    {
        var all = Array.ConvertAll(points, p => p.G);
        if (all.Length <= Most) return all;
        // (Where faces meet at an edge a mesh has the same point more than once.)
        var apart = new HashSet<Godot.Vector3>(all);
        if (apart.Count > Most) apart = Farthest(all);
        all = new Godot.Vector3[apart.Count];
        apart.CopyTo(all);
        return all;
    }

    static HashSet<Godot.Vector3> Farthest(Godot.Vector3[] all)
    {
        var found = new HashSet<Godot.Vector3>();
        foreach (var way in ways)
        {
            int best = 0;
            float far = float.MinValue;
            for (int i = 0; i < all.Length; i++)
            {
                float reach = all[i].Dot(way);
                if (reach > far) (far, best) = (reach, i);
            }

            found.Add(all[best]);
        }

        return found;
    }

    // Ways out from the middle of a ball, evenly spread: each a golden angle on from the last.
    static Godot.Vector3[] Ways()
    {
        var made = new Godot.Vector3[Most];
        float turn = MathF.PI * (3f - MathF.Sqrt(5f));
        for (int i = 0; i < Most; i++)
        {
            float up = 1f - 2f * (i + 0.5f) / Most, wide = MathF.Sqrt(1f - up * up);
            var (sin, cos) = MathF.SinCos(i * turn);
            made[i] = new Godot.Vector3(cos * wide, up, sin * wide);
        }

        return made;
    }
}
