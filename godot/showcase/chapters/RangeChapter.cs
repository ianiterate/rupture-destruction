using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The shooting range, walked through in the first person: a stand for each material, and a brick house behind them. Nothing here is told what to do
/// with which gun: that follows from the material and the blow.
/// </summary>
public partial class RangeChapter : Chapter
{
    const float Off = 13.5f, Between = 24f, Bend = 0.4f;     // m, degrees, m

    static readonly string[] boxes = ["b5431f", "2a4a63", "d9d2c2", "4a4d52"];

    readonly Walker walker = new() { Name = "Walker", Position = Vector3.Back * RangeHall.Line };
    RuptureBuilding house;

    /// <inheritdoc />
    internal override Walker Walker => walker;

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Rifle", "Cannon", "Grenade"];

    /// <inheritdoc />
    internal override string Status => $"{RuptureBulletMarks.Count} marks{Ahead()}";

    /// <inheritdoc />
    protected override void Build()
    {
        for (int i = 0; i < stands.Length; i++)
        {
            var turn = new Basis(Vector3.Up, -Mathf.DegToRad((i - (stands.Length - 1) / 2f) * Between));
            var on = Booth.Put(this, new Transform3D(turn, Vector3.Back * RangeHall.Line + turn * Vector3.Forward * Off), stands[i].Name, stands[i].Says);
            Furnish(i, on);
        }

        house = Raise("range", Vector3.Forward * 13.5f);
        Offer("House", house, "safety", "strain", "bending", "large_to_small", "ragged_break");
        Offer("Bullet marks", Common.Marks, "size", "most", "Depth", "widest", "slowest");
        Sides();
        AddChild(walker);
        walker.Here = false;
        walker.Stepped += hard => Common.Sounds.Play("step", walker.GlobalPosition, 0.1f + 0.14f * hard, 0.12f);
        Offer("Back to the line", walker.Home);
        Offer("Take the marks away", RuptureBulletMarks.Clear);
    }

    /// <inheritdoc />
    internal override void Enter()
    {
        walker.Here = true;
        walker.Home();
    }

    /// <inheritdoc />
    internal override void Leave() => walker.Here = false;

    /// <inheritdoc />
    internal override void Restore()
    {
        base.Restore();
        if (walker.Here) walker.MakeRoom();
    }

    // What is in the middle of the view.
    string Ahead()
    {
        var from = walker.Sight;
        using var ask = PhysicsRayQueryParameters3D.Create(from.Origin, from.Origin - from.Basis.Z * 60f, uint.MaxValue, [walker.GetRid()]);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ask);
        if (hit.Count == 0) return "";
        var body = hit["rid"].AsRid();
        if (RuptureObject.Of(body) is { Matter: { } matter }) return $"\nAhead: {matter.ResourcePath.GetFile().GetBaseName().Capitalize()}";
        if (hit["collider"].AsGodotObject() is Node one && one.GetChildren().OfType<RuptureDentable>().Any()) return "\nAhead: Steel, which only dents";
        return RuptureBuilding.Of(body) == house ? $"\nAhead: the house, {house.StandingShare:P0} of it standing" : "";
    }

    // Containers along both sides, stacked: what misses strikes them, and leaves its dents.
    void Sides()
    {
        var shapes = Array.ConvertAll(boxes, one => ContainerMesh.Make(Steelwork.Long, HallLooks.Painted(new Color(one), 0.6f)));
        var all = new List<RuptureDentable>();
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 7; i++)
            {
                // (Four on the floor, three on them, none quite in line.)
                bool above = i > 3;
                var at = new Vector3(side * (18f + Bend * ((i * 7 + side) % 3)), above ? Steelwork.Long.Y : 0f, above ? 7.6f - (i - 4) * 6.5f : 10.6f - i * 6.4f);
                var turn = new Basis(Vector3.Up, Mathf.DegToRad(side * 90f - (i * 5 % 3 - 1)));
                all.Add(Steelwork.Container(this, new Transform3D(turn, at), shapes[(i * 3 + side + 1) % shapes.Length], Steelwork.Long));
            }

        Offer("Containers", all, Steelwork.First);
    }
}
