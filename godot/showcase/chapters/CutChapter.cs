using System.Collections.Generic;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>Things to cut: with a saw that is moved through them, a laser that is drawn across, and shapes that are carved out.</summary>
public partial class CutChapter : Chapter
{
    const float Floor = 0.35f, Speed = 4.5f, Reach = 9.5f, Radius = 0.95f;      // m, m/s
    const float Slope = 38f;    // degrees: steep enough for what is cut to slide off

    readonly RuptureSaw blade = new() { Name = "Blade", Size = new Vector3(2f * Radius, 0.03f, 2f * Radius), Enabled = false };
    readonly Node3D disc = new();
    bool runs;

    /// <inheritdoc />
    internal override View View => new(new Vector3(1.1f, 2f, 0f), -17f, 6f, 19f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Laser", "Saw", "Carve", "Ball", "Rifle"];

    /// <inheritdoc />
    internal override string Status => blade.Cuts > 0 ? $"Cuts made by the blade: {blade.Cuts}" : "";

    static Vector3 Home => new(-Reach, 1.75f, 0f);

    /// <inheritdoc />
    protected override void Build()
    {
        Stock.Plinth(this, Vector3.Zero, new Vector3(15.6f, Floor, 4.4f));
        Breaks("Stone column", RuptureSamples.Column, new Vector3(-6f, Floor, 0f), "toughness", "pieces", "inside_scale", "close_holes", "smooth_inside");
        Breaks("Concrete wall", () => Stock.Block(new Vector3(3.3f, 3f, 0.4f), "concrete", "concrete", "broken", ("pieces", 140)), new Vector3(-2.7f, Floor, 0f), "toughness", "pieces", "inside_scale", "keep_surface", "separate_islands", "island_size");
        foreach (float x in new[] { 0.6f, 3.4f }) Trestle(new Vector3(x, Floor, 0f));
        Breaks("Timber", Timber, [new(2f, Floor + 0.87f, 0f), new(2.1f, Floor + 1.24f, 0f)], "toughness", "pieces", "inside_scale");
        Breaks("Steel beam", () => Stock.Beam(3f, 0.6f), new Vector3(6f, Floor, 0f), "toughness", "pieces");
        blade.Set("plane_axis", (int)BladeAxis.Y);
        blade.Set("kerf_width", 0.05f);
        blade.Set("push_apart", 0.8f);
        disc.AddChild(new MeshInstance3D { Mesh = SawMesh.Make(Radius, 0.024f) });
        blade.AddChild(disc);
        blade.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        AddChild(blade);
        Park();
        Offer("Blade", blade, "push_apart", "kerf_width", "strike_energy", "cut_on_leaving", "thinnest_part", "cooldown", "whole_pieces");
        Offer("Run the blade through the row", () => { Park(); runs = blade.Enabled = blade.Visible = true; });
    }

    void Park()
    {
        runs = blade.Enabled = blade.Visible = false;
        blade.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(Slope)), Home);
        blade.ResetPhysicsInterpolation();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!runs) return;
        blade.Position += Vector3.Right * (Speed * (float)delta);
        disc.RotateObjectLocal(Vector3.Up, 38f * (float)delta);
        if (blade.Position.X > Reach) Park();
    }

    /// <inheritdoc />
    internal override void Leave() => Park();

    /// <inheritdoc />
    internal override void Restore()
    {
        base.Restore();
        Park();
    }

    void Trestle(Vector3 at)
    {
        var orange = Stock.Hall.Orange;
        Stock.Solid(this, at + Vector3.Up * 0.8f, new Vector3(0.14f, 0.12f, 1.1f), orange);
        foreach (float z in new[] { -0.45f, 0.45f }) Stock.Solid(this, at + new Vector3(0f, 0.37f, z), new Vector3(0.1f, 0.74f, 0.1f), Stock.Hall.Steel);
        Stock.Solid(this, at + Vector3.Up * 0.03f, new Vector3(0.7f, 0.06f, 1.1f), Stock.Hall.Steel);
    }

    // Two sawn beams, one on the other.
    static RuptureObject Timber(int which)
    {
        const float thick = 0.36f;
        var made = Stock.Breaks("timber", "timber", ("pieces", 70), ("own_style", true), ("pattern", (int)FracturePattern.Splinters), ("axis", 0), ("seed", which + 1));
        made.Moves = true;
        RuptureSamples.Box(made, "Beam", Vector3.Up * (thick / 2f), new Vector3(4.3f - which * 0.5f, thick, thick), Stock.Surface("timber"));
        return made;
    }
}
