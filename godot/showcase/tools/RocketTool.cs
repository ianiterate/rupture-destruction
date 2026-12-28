using Godot;

namespace Rupture.Showcase;

/// <summary>A rocket that flies where the mouse pointed and goes off on what it meets. Its blast is a charge of Rupture's.</summary>
public partial class RocketTool : HandTool
{
    const float Speed = 55f;    // m/s

    readonly RuptureCharge charge = new() { Name = "Charge" };
    readonly Explosion look = new();

    /// <inheritdoc />
    internal override string Title => "Rocket";

    /// <inheritdoc />
    internal override string Hint => "Click: fire";

    /// <inheritdoc />
    protected override GodotObject Works => charge;

    /// <inheritdoc />
    protected override string[] First => ["energy", "radius", "falloff", "chaos"];

    /// <inheritdoc />
    public override void _Ready()
    {
        charge.Set("energy", 3e6f);
        charge.Set("radius", 3.4f);
        AddChild(charge);
        AddChild(look);
        charge.Exploded += _ => look.At(charge.GlobalPosition, charge.Radius);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        var from = aim.From + aim.Way * 1.4f + aim.Way.Cross(Vector3.Up).Normalized() * 0.4f + Vector3.Down * 0.3f;
        var rocket = new Rocket { Way = (aim.Point - from).Normalized(), Speed = Speed, Met = GoOff };
        In.Common.Sounds.Play("rocket_launch", from, 0.55f);
        Thrown.AddChild(rocket);
        rocket.GlobalTransform = new Transform3D(Basis.LookingAt(rocket.Way, Mathf.Abs(rocket.Way.Y) > 0.98f ? Vector3.Right : Vector3.Up), from);
    }

    /// <inheritdoc />
    internal override void Clear() => look.Clear();

    void GoOff(Vector3 at)
    {
        charge.GlobalPosition = at;
        charge.Explode();
        In.Common.Eye.Shake(0.75f);
    }
}
