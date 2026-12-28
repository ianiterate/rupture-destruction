using System;
using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>What a tool reaches, as lines in its own space, for the editor to draw: strong ones, and faint ones for its outer edge.</summary>
sealed class ToolOutline
{
    const int Steps = 32;       // sides of a circle

    /// <summary>Pairs of points.</summary>
    internal readonly List<Vector3> strong = new(), faint = new();

    /// <summary>What to divide lengths by: the scale of a node whose tool does not grow with it.</summary>
    internal Vector3 per = Vector3.One;

    /// <summary>Its colour: warm for what heats and blasts, blue for what blows.</summary>
    internal bool warm;

    internal void Line(Vector3 from, Vector3 to, bool soft = false)
    {
        var into = soft ? faint : strong;
        into.Add(from / per); into.Add(to / per);
    }

    internal void Circle(Vector3 middle, Vector3 one, Vector3 other, bool soft = false)
    {
        var last = middle + one;
        for (int i = 1; i <= Steps; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / Steps);
            var next = middle + one * cos + other * sin;
            Line(last, next, soft);
            last = next;
        }
    }

    internal void Sphere(Vector3 middle, float radius, bool soft = false)
    {
        Vector3 x = Vector3.Right * radius, y = Vector3.Up * radius, z = Vector3.Back * radius;
        Circle(middle, x, y, soft); Circle(middle, y, z, soft); Circle(middle, z, x, soft);
    }

    internal void Box(Vector3 size) => Box(size, Vector3.Zero);

    internal void Box(Vector3 size, Vector3 middle)
    {
        var half = size * 0.5f;
        for (int axis = 0; axis < 3; axis++)
            for (int corner = 0; corner < 4; corner++)
            {
                var from = -half;
                if ((corner & 1) != 0) from[(axis + 1) % 3] = half[(axis + 1) % 3];
                if ((corner & 2) != 0) from[(axis + 2) % 3] = half[(axis + 2) % 3];
                var to = from; to[axis] = half[axis];
                Line(middle + from, middle + to);
            }
    }

    /// <summary>An arrow from the middle along the forward (-Z) axis.</summary>
    internal void Arrow(float length)
    {
        var tip = Vector3.Forward * length;
        Line(Vector3.Zero, tip);
        foreach (float side in stackalloc[] { -1f, 1f }) Line(tip, tip * 0.7f + Vector3.Right * (length * 0.12f * side));
    }
}
