using System.Collections.Generic;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>A bomb among columns, one of them behind a wall that shields it, and a fan that takes along what is loose.</summary>
public partial class BlastChapter : Chapter
{
    const float Far = 3.7f;     // m from the bomb
    const uint Shield = 1u << 9;

    readonly RuptureCharge bomb = new() { Name = "Bomb" };
    readonly Explosion look = new();
    readonly Fan fan = new() { Name = "Fan" };
    float freed;

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.6f, 2.4f, 0f), -14f, 9f, 21f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Charge", "Rocket", "Wind", "Twister", "Ball"];

    /// <inheritdoc />
    internal override string Status => (freed > 0f ? $"The blast broke {freed / 1000f:0.0} t free. " : "") + (fan.Runs ? $"The fan pushes {fan.Wind.Pushing} pieces" : "");

    /// <inheritdoc />
    protected override void Build()
    {
        Bomb();
        Offer("Bomb", bomb, "energy", "radius", "chaos", "delay", "falloff");
        // (One stands behind a wall of the hall's own blocks, as far away as the others.)
        Stock.Solid(this, new Vector3(-2f, 1.35f, 0f), new Vector3(0.6f, 2.7f, 2.4f), Stock.Hall.Block).CollisionLayer = 1u | Shield;
        AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.62f, 0.14f, 2.42f), Material = Stock.Hall.Orange }, Position = new Vector3(-2f, 2.5f, 0f) });
        Breaks("Columns", _ => RuptureSamples.Column(), [new(-Far, 0f, 0f), new(Far, 0f, 0f), new(0f, 0f, -Far)], "toughness", "pieces", "piece_life");
        Breaks("Crates", i => Stock.Crate(0.9f, i + 1), [new(1.9f, 0f, 3.3f), new(3f, 0f, 3.1f), new(4.3f, 0f, 2.6f), new(2.4f, 0.9f, 3.2f)], "pieces", "toughness", "hold_together");
        Breaks("Brick wall", () => Bricks(new Vector3(4.6f, 2.7f, 0.25f)), new Vector3(4.4f, 0f, -4.6f), "toughness", "pieces", "hold_together");
        // (Cones, two rows of them before the fan: light enough to go with it.)
        for (int i = 0; i < 8; i++) AddChild(new Cone { Name = $"Cone{i + 1}", Position = new Vector3(-5.4f + i / 2 * 0.95f, 0f, -3.2f + i / 2 * 0.4f + i % 2 * 0.95f) });
        fan.Transform = new Transform3D(Basis.LookingAt(new Vector3(1f, 0f, 0.42f).Normalized()), new Vector3(-7.4f, 0f, -3.4f));
        AddChild(fan);
        fan.Wind.Position = new Vector3(0f, 2.2f, -8.6f);
        fan.Wind.Set("size", new Vector3(8f, 4.4f, 16f));
        fan.Wind.Set("strength", 15f);
        Offer("Wind", fan.Wind, "strength", "gusts", "size", "heaviest", "gust_size", "gust_speed", "moves_dust");
        Offer("Set off the bomb", bomb.Explode);
        Offer("Fan on and off", () => fan.Runs = !fan.Runs);
    }

    static RuptureObject Bricks(Vector3 size) => Stock.Block(size, "brick", "brick", "brick_inside", ("pieces", 240), ("hold_together", true), ("own_style", true), ("pattern", (int)FracturePattern.Bricks));

    // Three drums strapped together, with a charge on top.
    void Bomb()
    {
        var stand = new Node3D { Name = "BombLook" };
        var paint = HallLooks.Painted(Look.Orange, 0.45f);
        for (int i = 0; i < 3; i++)
        {
            var drum = Stock.Turned(Stock.Drum, paint, 40);
            drum.Position = Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 3f) * 0.36f;
            stand.AddChild(drum);
        }

        var charge = new ChargeLook { Position = Vector3.Up * 0.88f, Scale = Vector3.One * 1.3f };
        stand.AddChild(charge);
        AddChild(stand);
        bomb.Position = Vector3.Up * 0.9f;
        bomb.Set("energy", 3e6f);
        bomb.Set("radius", 6.5f);
        bomb.Set("shielded_by", Shield);
        AddChild(bomb);
        AddChild(look);
        bomb.Exploded += mass =>
        {
            freed = mass;
            stand.Visible = false;
            look.At(bomb.GlobalPosition, bomb.Radius);
            Common.Eye.Shake(1f);
        };
        Bombs = stand;
    }

    Node3D Bombs { get; set; }

    /// <inheritdoc />
    internal override void Leave() => fan.Runs = false;

    /// <inheritdoc />
    internal override void Restore()
    {
        base.Restore();
        (freed, fan.Runs, Bombs.Visible) = (0f, false, true);
    }
}
