using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Samples;

/// <summary>
/// A solid turned round its upright axis from a profile: a column, a vase, a saw blade. Its surface is closed, and one unit of its texture
/// coordinates is about a metre.
/// </summary>
[Tool]
[GlobalClass]
public partial class Turned : PrimitiveMesh
{
    const float Sharp = 0.8f;       // the cosine between two bands of the profile: less and the edge between them is seen

    readonly List<Vector3> points = new(), sides = new();
    readonly List<Vector2> cloth = new();
    readonly List<int> corners = new();
    Vector3[] profile = { new(0f, 0f, 0f), new(0f, 0.5f, 0f), new(1f, 0.5f, 0f), new(1f, 0f, 0f) };
    int around = 64, flutes = 20;
    float deep = 0.035f;

    /// <summary>From the middle of its foot, up its outside and back to its axis: for each ring its height (x), its radius (y), and its outline (z): 0 round, 1 square, 2 fluted.</summary>
    [Export] public Vector3[] Profile { get => profile; set { profile = value; RequestUpdate(); } }

    /// <summary>How many sides it has.</summary>
    [Export] public int Around { get => around; set { around = Math.Max(3, value); RequestUpdate(); } }

    /// <summary>How many flutes a fluted ring has.</summary>
    [Export] public int Flutes { get => flutes; set { flutes = value; RequestUpdate(); } }

    /// <summary>How deep they are, m.</summary>
    [Export] public float Deep { get => deep; set { deep = value; RequestUpdate(); } }

    /// <inheritdoc />
    public override Godot.Collections.Array _CreateMeshArray()
    {
        points.Clear(); sides.Clear(); cloth.Clear(); corners.Clear();
        float along = 0f;
        for (int band = 0; band + 1 < profile.Length; band++)
        {
            float next = along + new Vector2(profile[band + 1].X - profile[band].X, profile[band + 1].Y - profile[band].Y).Length();
            int low = Ring(band, band, along), high = Ring(band + 1, band, next);
            along = next;
            for (int i = 0; i < around; i++)
            {
                if (profile[band].Y > 0f) corners.AddRange(new[] { low + i, low + i + 1, high + i });
                if (profile[band + 1].Y > 0f) corners.AddRange(new[] { low + i + 1, high + i + 1, high + i });
            }
        }

        var all = new Godot.Collections.Array();
        all.Resize((int)Mesh.ArrayType.Max);
        all[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        all[(int)Mesh.ArrayType.Normal] = sides.ToArray();
        all[(int)Mesh.ArrayType.TexUV] = cloth.ToArray();
        all[(int)Mesh.ArrayType.Tangent] = Ways();
        all[(int)Mesh.ArrayType.Index] = corners.ToArray();
        return all;
    }

    // One ring of points for one of the two bands it is between. Returns where it starts.
    int Ring(int ring, int band, float along)
    {
        int start = points.Count;
        float wide = Math.Max(profile[band].Y, profile[band + 1].Y);
        for (int i = 0; i <= around; i++)
        {
            float a = i % around * MathF.Tau / around;      // (the last is the first again, exactly)
            points.Add(At(ring, a));
            sides.Add(Side(ring, band, a));
            cloth.Add(new Vector2(i * MathF.Tau / around * wide, -along));
        }

        return start;
    }

    Vector3 At(int ring, float a)
    {
        var (sin, cos) = MathF.SinCos(a);
        float radius = Radius(ring, a);
        return new Vector3(cos * radius, profile[ring].X, sin * radius);
    }

    float Radius(int ring, float a) => profile[ring].Z switch
    {
        1f => profile[ring].Y / MathF.Max(MathF.Abs(MathF.Cos(a)), MathF.Abs(MathF.Sin(a))),
        2f => profile[ring].Y - deep * 0.5f * (1f + MathF.Cos(a * flutes)),
        _ => profile[ring].Y,
    };

    // Smooth over to the next band where the profile hardly turns; an edge where it does.
    Vector3 Side(int ring, int band, float a)
    {
        var own = Side(band, a);
        int other = ring == band ? band - 1 : band + 1;
        if (other < 0 || other + 1 >= profile.Length) return own;
        var next = Side(other, a);
        return own.Dot(next) > Sharp ? (own + next).Normalized() : own;
    }

    Vector3 Side(int band, float a)
    {
        const float Near = 1e-3f;
        // (A square's corner is seen from its own side.)
        if (profile[band].Z is 1f && profile[band + 1].Z is 1f && MathF.Abs(profile[band].X - profile[band + 1].X) > Near)
        {
            var (sin, cos) = MathF.SinCos(a);
            return MathF.Abs(cos) >= MathF.Abs(sin) ? new Vector3(MathF.Sign(cos), 0f, 0f) : new Vector3(0f, 0f, MathF.Sign(sin));
        }

        int wide = profile[band].Y > profile[band + 1].Y ? band : band + 1;
        var up = At(band + 1, a) - At(band, a);
        var round = At(wide, a + Near) - At(wide, a - Near);
        return up.Cross(round).Normalized();
    }

    float[] Ways()
    {
        var ways = new float[points.Count * 4];
        for (int i = 0; i < points.Count; i++)
        {
            var round = Vector3.Up.Cross(sides[i]);
            round = round.LengthSquared() > 1e-6f ? -round.Normalized() : Vector3.Right;
            ways[i * 4] = round.X; ways[i * 4 + 1] = round.Y; ways[i * 4 + 2] = round.Z; ways[i * 4 + 3] = 1f;
        }

        return ways;
    }
}
