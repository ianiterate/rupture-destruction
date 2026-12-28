using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// A wave runs through a street. A light one breaks the glass it passes, a strong one takes the walls along with it, and what comes down
/// then does so by its own weight. A second <see cref="RuptureZone"/> holds everything loose still in the air. The scene holds one baked
/// house, and this script stands copies of it along the street, which share its shapes.
/// </summary>
public partial class ShockwaveDemo : DemoStage
{
    readonly List<RuptureBuilding> street = new();
    RuptureZone wave, hold;

    /// <summary>How many houses stand on each side of the street.</summary>
    [Export] public int Count { get; set; } = 3;

    /// <summary>From the middle of one house to the middle of the next, m.</summary>
    [Export] public float Apart { get; set; } = 12f;

    /// <summary>What the light wave does to parts, kJ for each cubic metre: enough for glass.</summary>
    [Export] public float Light { get; set; } = 20f;

    /// <summary>What the strong one does, kJ for each cubic metre: enough for brick too.</summary>
    [Export] public float Strong { get; set; } = 160f;

    /// <inheritdoc />
    protected override string Keys => "1  A light shockwave: the glass goes\n2  A strong one: the walls go too\n3  Hold everything loose in the air, and let go\n4  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Standing: {street.Average(house => house.StandingShare):P0} of the street";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        wave = GetNode<RuptureZone>("Shockwave");
        hold = GetNode<RuptureZone>("Hold");
        var first = Thing<RuptureBuilding>();
        street.Add(first);
        // (The first stands at the near end of the left side. Those across the street look at it.)
        for (int i = 1; i < 2 * Count; i++)
        {
            var next = (RuptureBuilding)first.Duplicate();
            next.Structure = first.Structure;       // (one bake for them all)
            next.Position += Vector3.Forward * (i / 2 * Apart);
            if (i % 2 == 1)
            {
                next.Position = new Vector3(-next.Position.X, next.Position.Y, next.Position.Z);
                next.RotateY(Mathf.Pi);
            }

            AddChild(next);
            street.Add(next);
        }
    }

    /// <summary>Sends a wave through the street.</summary>
    /// <param name="damage">What it does to parts, kJ for each cubic metre.</param>
    public void Send(float damage)
    {
        wave.Set("damage", damage);
        wave.Fire();
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) Send(Light);
        if (key == 2) Send(Strong);
        if (key == 3 && hold.Acting) hold.Stop();
        else if (key == 3) hold.Fire();
        if (key != 4) return;
        wave.Stop();
        hold.Stop();
        RuptureLimits.RestoreAll();
    }
}
