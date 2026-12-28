using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>A cabinet with a dark screen that draws how the ground goes: the last few seconds of it, newest at the right.</summary>
public partial class Seismograph : Node3D
{
    const float Wide = 1.9f, High = 0.8f, Seconds = 6f, Full = 0.8f, Thick = 0.016f;       // m, s, g
    const float Gravity = 9.81f, Sill = 1.15f;

    readonly Queue<float> trace = new();
    readonly ImmediateMesh line = new();
    StandardMaterial3D glows;

    /// <summary>How hard the ground shakes now, as a share of gravity: the most of the last half second.</summary>
    internal float Felt { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        var paint = HallLooks.Painted(Look.Orange, 0.45f);
        var dark = new StandardMaterial3D { AlbedoColor = new Color("0b0c0e"), Roughness = 0.25f };
        Stock.Solid(this, new Vector3(0f, Sill / 2f, 0f), new Vector3(1.1f, Sill, 0.5f), Stock.Hall.Steel);
        Stock.Solid(this, new Vector3(0f, Sill + High / 2f, 0f), new Vector3(Wide + 0.14f, High + 0.14f, 0.22f), paint);
        AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(Wide, High, 0.02f), Material = dark }, Position = new Vector3(0f, Sill + High / 2f, 0.112f) });
        Grid();
        Stock.Name(this, "The ground", new Vector3(0f, Sill * 0.72f, 0.26f), 0.13f, Look.Cream);
        glows = Glow(Look.Orange, 3.2f);
        AddChild(new MeshInstance3D { Mesh = line, Position = new Vector3(0f, Sill + High / 2f, 0.128f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    void Grid()
    {
        var faint = Glow(new Color(0.35f, 0.34f, 0.32f), 0.35f);
        void Rule(Vector3 at, Vector3 size) => AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size, Material = faint }, Position = at + new Vector3(0f, Sill + High / 2f, 0.123f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (int i = 1; i < (int)Seconds; i++) Rule(new Vector3(i * Wide / Seconds - Wide / 2f, 0f, 0f), new Vector3(0.004f, High, 0.002f));
        foreach (float up in new[] { -0.5f, 0f, 0.5f }) Rule(new Vector3(0f, up * High / 2f, 0f), new Vector3(Wide, 0.004f, 0.002f));
    }

    static StandardMaterial3D Glow(Color colour, float strength) => new()
    {
        AlbedoColor = Colors.Black,
        EmissionEnabled = true,
        Emission = colour,
        EmissionEnergyMultiplier = strength,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        var shaking = RuptureZone.ShakingAt(GlobalPosition) / Gravity;
        float most = shaking.Length();
        Felt = Mathf.Max(most, Felt - (float)delta * Mathf.Max(0.05f, Felt) * 2f);
        if (most < 0.001f && Felt < 0.005f) Felt = 0f;
        trace.Enqueue(Mathf.Clamp(shaking.Dot(GlobalBasis.Z) + shaking.Dot(GlobalBasis.X), -Full, Full));
        while (trace.Count > (int)(Seconds / delta)) trace.Dequeue();
        Draw();
    }

    // A ribbon as thick everywhere, however steep it runs.
    void Draw()
    {
        line.ClearSurfaces();
        var all = trace.ToArray();
        if (all.Length < 3) return;
        float step = Wide / (Seconds * Engine.PhysicsTicksPerSecond), right = Wide / 2f - 0.02f;
        Vector2 Point(int i) => new(right - (all.Length - 1 - i) * step, all[i] / Full * High * 0.46f);
        line.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, glows);
        for (int i = 0; i < all.Length; i++)
        {
            var at = Point(i);
            if (at.X < -Wide / 2f + 0.02f) continue;
            var along = (Point(Math.Min(i + 1, all.Length - 1)) - Point(Math.Max(i - 1, 0))).Normalized();
            var off = new Vector2(-along.Y, along.X) * (Thick / 2f);
            foreach (float side in new[] { 1f, -1f })
            {
                line.SurfaceSetNormal(Vector3.Back);
                line.SurfaceAddVertex(new Vector3(at.X + off.X * side, at.Y + off.Y * side, 0f));
            }
        }

        line.SurfaceEnd();
    }

    /// <summary>Its screen is empty again.</summary>
    internal void Clear()
    {
        trace.Clear();
        Felt = 0f;
    }
}
