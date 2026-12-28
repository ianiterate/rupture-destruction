using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>What does not break yet shows what it went through: five panels to shoot at, and steel that dents and bends.</summary>
public partial class MarksChapter : Chapter
{
    const float Foot = 0.35f, Wide = 1.9f, High = 2.3f, Apart = 2.25f, Left = -7.4f;       // m
    const int Shots = 9;

    static readonly string[] matters = ["Concrete", "Brick", "Timber", "Steel", "Glass"];

    readonly RandomNumberGenerator dice = new() { Seed = 11 };
    readonly List<RuptureDentable> dented = new();

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.6f, 2f, 0f), -10f, 6f, 21.5f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Rifle", "Ball", "Rocket", "Charge", "Touch"];

    /// <inheritdoc />
    internal override string Status => $"{RuptureBulletMarks.Count} bullet marks, {dented.Sum(one => one.Dents)} dents";

    /// <inheritdoc />
    protected override void Build()
    {
        Offer("Bullet marks", Common.Marks, "size", "most", "Depth", "widest", "slowest");
        Panels();
        Container(new Transform3D(new Basis(Vector3.Up, 0.42f), new Vector3(6.4f, 0f, -3.2f)));
        Drums(new Vector3(5.2f, 0f, 1.6f));
        Lamp(new Vector3(8f, 0f, 1.4f));
        Offer("A burst in every panel", Burst);
        Offer("Take the marks away", RuptureBulletMarks.Clear);
        Offer("Take the dents out", () => RuptureDentable.RestoreAll());
    }

    void Panels()
    {
        Stock.Plinth(this, new Vector3(Left + 2f * Apart, 0f, 0f), new Vector3(5f * Apart + 0.4f, Foot, 1.4f));
        for (int i = 0; i <= 5; i++) Stock.Solid(this, new Vector3(Left + (i - 0.5f) * Apart, Foot + 1.25f, 0f), new Vector3(0.14f, 2.5f, 0.3f), Stock.Hall.Steel);
        for (int i = 0; i < 5; i++)
        {
            Stock.Solid(this, new Vector3(Left + i * Apart, Foot + High + 0.11f, 0f), new Vector3(Apart - 0.14f, 0.14f, 0.3f), Stock.Hall.Steel);
            Stock.Name(this, matters[i], new Vector3(Left + i * Apart, Foot * 0.42f, 0.71f), 0.15f, Look.Ink);
        }

        Breaks("Panels", Panel, Enumerable.Range(0, 5).Select(i => new Vector3(Left + i * Apart, Foot, 0f)).ToArray(), "show_cracks", "show_dents", "toughness", "damage_adds_up", "hold_together");
    }

    static RuptureObject Panel(int which)
    {
        var (thick, look, inside, pieces) = which switch
        {
            0 => (0.24f, "concrete", "broken", 110),
            1 => (0.24f, "brick", "brick_inside", 130),
            2 => (0.12f, "timber", "timber", 80),
            3 => (0.03f, "steel", "steel", 40),
            _ => (0.024f, "glass", "glass", 60),
        };
        var made = Stock.Block(new Vector3(Wide, High, thick), look, matters[which].ToLowerInvariant(), inside, ("pieces", pieces), ("hold_together", true), ("seed", which + 1));
        if (which == 1) Cut(made, FracturePattern.Bricks);
        if (which == 2) Cut(made, FracturePattern.Splinters);
        if (which == 4) Cut(made, FracturePattern.Radial);
        return made;
    }

    static void Cut(RuptureObject made, FracturePattern pattern)
    {
        made.Set("own_style", true);
        made.Set("pattern", (int)pattern);
        if (pattern == FracturePattern.Radial) made.Set("axis_mode", (int)AxisMode.Thinnest);
    }

    // Nine shots in each, scattered as from the hip.
    void Burst()
    {
        var space = GetWorld3D().DirectSpaceState;
        for (int i = 0; i < 5; i++)
            for (int shot = 0; shot < Shots; shot++)
            {
                var at = new Vector3(Left + i * Apart + dice.RandfRange(-0.75f, 0.75f), Foot + dice.RandfRange(0.4f, 1.95f), 0f);
                var ray = PhysicsRayQueryParameters3D.Create(ToGlobal(at + new Vector3(0.6f, 0.2f, 6f)), ToGlobal(at + Vector3.Forward));
                RuptureBulletMarks.Leave(space.IntersectRay(ray));
            }
    }

    // Three, two and one, of three colours.
    void Drums(Vector3 at)
    {
        Material[] paints = [HallLooks.Painted(Look.Orange, 0.45f), HallLooks.Painted(new Color("2a4a63"), 0.45f), HallLooks.Painted(new Color("d9d2c2"), 0.5f)];
        for (int row = 0, count = 0; row < 3; row++)
            for (int i = 0; i < 3 - row; i++, count++)
            {
                dented.Add(Steelwork.Drum(this, at + new Vector3((i - (2 - row) / 2f) * 0.66f, row * 0.885f, 0f), paints[count % 3]));
            }

        Offer("Drums", dented.Skip(1).ToArray(), Steelwork.First);
    }

    void Container(Transform3D at)
    {
        dented.Add(Steelwork.Container(this, at, ContainerMesh.Make(Steelwork.Short, HallLooks.Painted(new Color("b5431f"), 0.6f)), Steelwork.Short));
        Offer("Container", dented[^1], Steelwork.First);
    }

    void Lamp(Vector3 at)
    {
        var body = new StaticBody3D { Name = "LampPost", Position = at };
        body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.09f, Height = 5.4f }, Position = Vector3.Up * 2.7f });
        body.AddChild(Stock.Turned([new(0f, 0f, 0f), new(0f, 0.2f, 0f), new(0.04f, 0.2f, 0f), new(0.04f, 0.11f, 0f), new(0.9f, 0.11f, 0f), new(0.94f, 0.085f, 0f), new(5.4f, 0.055f, 0f), new(5.4f, 0f, 0f)], HallLooks.Painted(new Color("2c2f34"), 0.5f), 24));
        AddChild(body);
        dented.Add(Steelwork.Dents(body, 4f));
        Stock.Solid(this, at + new Vector3(-0.42f, 5.42f, 0f), new Vector3(1f, 0.06f, 0.07f), Stock.Hall.Steel);
        Stock.Solid(this, at + new Vector3(-0.95f, 5.38f, 0f), new Vector3(0.6f, 0.1f, 0.24f), Stock.Hall.Steel);
        AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.5f, 0.02f, 0.18f), Material = Stock.Hall.Lamp }, Position = at + new Vector3(-0.95f, 5.325f, 0f) });
        Offer("Lamp post", dented[^1], Steelwork.First);
    }
}
