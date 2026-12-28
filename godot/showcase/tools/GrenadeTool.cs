using Godot;

namespace Rupture.Showcase;

/// <summary>Grenades for whoever walks: each flies in an arc and goes off on what it meets. Its blast is a charge of Rupture's.</summary>
public partial class GrenadeTool : HandTool
{
    const float Speed = 38f, Weight = 0.3f, Wide = 0.045f, Every = 0.55f, Life = 8f;       // m/s, kg, m, s, s

    readonly RuptureCharge charge = new() { Name = "Charge" };
    readonly Explosion look = new();
    readonly Flash flash = new();
    readonly SphereMesh shape = new() { Radius = Wide / 2f, Height = Wide, RadialSegments = 20, Rings = 10, Material = ToolLooks.Steel };
    Grip grip;
    float wait;

    /// <inheritdoc />
    internal override string Title => "Grenade";

    /// <inheritdoc />
    internal override string Hint => "Click: fire";

    /// <inheritdoc />
    internal override Grip Grip => grip ??= new Grip
    {
        Model = "launcher",
        Looks = [ToolLooks.Gun, ToolLooks.Paint, ToolLooks.Rubber],
        At = new Vector3(0.155f, -0.225f, -0.33f),
        Muzzle = new Vector3(0f, 0.092f, -0.45f),
        Kick = 1.8f,
        Push = 0.06f,
        Flare = 0.22f,
    };

    /// <inheritdoc />
    protected override GodotObject Works => charge;

    /// <inheritdoc />
    protected override string[] First => ["energy", "radius", "falloff", "chaos"];

    /// <inheritdoc />
    public override void _Ready()
    {
        charge.Set("energy", 9e5f);
        charge.Set("radius", 2.4f);
        foreach (var one in new Node[] { charge, look, flash }) AddChild(one);
        charge.Exploded += _ => look.At(charge.GlobalPosition, charge.Radius);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) => wait -= (float)delta;

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        if (wait > 0f) return;
        wait = Every;
        var from = Leaves(aim);
        var body = new Grenade { Name = "Grenade", Mass = Weight, Met = GoOff };
        body.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Wide / 2f } });
        body.AddChild(new MeshInstance3D { Mesh = shape });
        Throw(body, from, Lob(aim.Point - from) * Speed, Life);
        In.Common.Sounds.Play("grenade", from, 0.5f, 0.04f);
        flash.At(from, 0.8f, 4f, 0.05f);
    }

    /// <inheritdoc />
    internal override void Clear() => look.Clear();

    // Thrown so high that it comes down where one aims; as far as it can when that is farther.
    Vector3 Lob(Vector3 way)
    {
        float far = new Vector2(way.X, way.Z).Length(), fall = -In.Common.Eye.Walker.GetGravity().Y, square = Speed * Speed;
        float root = square * square - fall * (fall * far * far + 2f * way.Y * square);
        if (far < 0.5f) return way.Normalized();
        float slope = root < 0f ? 1f : (square - Mathf.Sqrt(root)) / (fall * far);
        return new Vector3(way.X / far, slope, way.Z / far).Normalized();
    }

    void GoOff(Vector3 at)
    {
        charge.GlobalPosition = at;
        charge.Explode();
        float near = at.DistanceTo(In.Common.Eye.GlobalPosition);
        In.Common.Eye.Shake(Mathf.Clamp(6f / Mathf.Max(near, 1f), 0f, 1f));
    }
}
