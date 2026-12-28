using Godot;

namespace Rupture.Showcase;

/// <summary>A fan as high as a man in a ring on a stand, and the wind before it. It blows along its -Z.</summary>
public partial class Fan : Node3D
{
    const float Radius = 1.35f, Axle = 1.75f, Fastest = 26f;       // m, rad/s
    const int Blades = 6;

    readonly Node3D wheel = new() { Position = Vector3.Up * Axle };
    readonly Streaks streaks = new() { Half = new Vector2(1.1f, 1.1f), Position = Vector3.Up * Axle };
    readonly Hum blows = new("wind", 0.6f) { Fade = 1.2f };
    float speed;

    /// <summary>The wind.</summary>
    internal RuptureWindBox Wind { get; } = new() { Name = "Wind", Enabled = false };

    /// <summary>Whether it runs.</summary>
    internal bool Runs
    {
        get => Wind.Enabled;
        set => (Wind.Enabled, streaks.Blows, blows.Strength) = (value, value, value ? 1f : 0f);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        var steel = HallLooks.Painted(new Color("232529"), 0.5f);
        Vector3[] tube = [new(0f, Radius, 0f), new(0f, Radius + 0.09f, 0f), new(0.5f, Radius + 0.09f, 0f), new(0.5f, Radius, 0f), new(0f, Radius, 0f)];
        var ring = Stock.Turned(tube, HallLooks.Painted(Look.Orange, 0.45f), 64);
        ring.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), new Vector3(0f, Axle, -0.25f));
        AddChild(ring);
        for (int i = 0; i < Blades; i++)
        {
            var arm = new Node3D { Rotation = new Vector3(0f, 0f, i * Mathf.Tau / Blades) };
            arm.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.4f, Radius - 0.2f, 0.02f), Material = steel }, Position = Vector3.Up * (Radius + 0.12f) / 2f, Rotation = new Vector3(0f, 0.55f, 0f) });
            wheel.AddChild(arm);
        }

        var hub = Stock.Turned(Stock.Bar(0.2f, 0.36f), steel, 32);
        hub.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), Vector3.Forward * 0.18f);
        wheel.AddChild(hub);
        AddChild(wheel);
        // (Three bars behind the blades hold the axle, and two feet the ring.)
        for (int i = 0; i < 3; i++) AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.06f, 2f * Radius, 0.06f), Material = steel }, Position = new Vector3(0f, Axle, 0.24f), Rotation = new Vector3(0f, 0f, i * Mathf.Pi / 3f) });
        foreach (float x in new[] { -1f, 1f }) Stock.Solid(this, new Vector3(x, 0.5f, 0f), new Vector3(0.12f, 1f, 0.5f), steel);
        Stock.Solid(this, new Vector3(0f, 0.08f, 0f), new Vector3(2.6f, 0.16f, 1.1f), steel);
        var guard = new StaticBody3D { Position = Vector3.Up * Axle };
        guard.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 2.6f, 0.5f) } });
        AddChild(guard);
        AddChild(Wind);
        AddChild(streaks);
        AddChild(blows);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        speed = Mathf.MoveToward(speed, Runs ? Fastest : 0f, (float)delta * (Runs ? 14f : 7f));
        wheel.RotateZ(speed * (float)delta);
    }
}
