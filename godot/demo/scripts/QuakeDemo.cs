using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// An earthquake under a low, a middling and a tall building. Each answers at its own rate, so a slow earthquake brings down the tall one and
/// a quick one the low one. Their Strain is on: the loads decide what falls.
/// </summary>
public partial class QuakeDemo : DemoStage
{
    const float Gravity = 9.81f;

    RuptureZone quake;
    float felt;

    /// <summary>The slow one: how hard, as a share of gravity, and how many shakes a second.</summary>
    [Export] public Vector2 Slow { get; set; } = new(0.2f, 1.3f);

    /// <summary>The quick one: how hard, as a share of gravity, and how many shakes a second.</summary>
    [Export] public Vector2 Quick { get; set; } = new(0.3f, 5f);

    /// <summary>The strong one: how hard, as a share of gravity, and how many shakes a second.</summary>
    [Export] public Vector2 Strong { get; set; } = new(0.6f, 3f);

    /// <inheritdoc />
    protected override string Keys => "1  A slow earthquake: the tall building goes\n2  A quick one: the low building goes\n3  A strong one: all three go\n4  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => string.Join("\n", Things<RuptureBuilding>().Select(one => $"{one.Name}: {one.StandingShare:P0} stands").Prepend($"The ground shakes at {felt:P0} of gravity"));

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        quake = Thing<RuptureZone>();
    }

    /// <summary>Shakes the ground.</summary>
    /// <param name="how">How hard, as a share of gravity, and how many shakes a second.</param>
    public void Shake(Vector2 how)
    {
        quake.Set("shake", how.X);
        quake.Set("shake_rate", how.Y);
        quake.Fire();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        // The camera stands on the ground too. This one call says how that goes, for a game to use as it likes.
        var shaking = RuptureZone.ShakingAt(LookAtPoint);
        felt = Mathf.Max(shaking.Length() / Gravity, Mathf.Lerp(felt, 0f, 2f * (float)delta));
        float turns = Mathf.Tau * Mathf.Max(0.1f, quake.Get("shake_rate").AsSingle());
        var (h, v) = (View.GlobalBasis.X.Dot(shaking), View.GlobalBasis.Y.Dot(shaking));
        (View.HOffset, View.VOffset) = (-h / (turns * turns), -v / (turns * turns));
        base._Process(delta);
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) Shake(Slow);
        if (key == 2) Shake(Quick);
        if (key == 3) Shake(Strong);
        if (key != 4) return;
        quake.Stop();
        RuptureLimits.RestoreAll();
    }
}
