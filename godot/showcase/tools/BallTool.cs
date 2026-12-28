using Godot;

namespace Rupture.Showcase;

/// <summary>A wrecking ball, thrown where the mouse points.</summary>
public partial class BallTool : HandTool
{
    const float Life = 14f;     // s

    static readonly float gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    /// <inheritdoc />
    internal override string Title => "Ball";

    /// <inheritdoc />
    internal override string Hint => "Click: throw it";

    /// <inheritdoc />
    protected override string[] First => [nameof(Mass), nameof(Radius), nameof(Speed)];

    /// <summary>What it weighs, kg.</summary>
    [Export(PropertyHint.Range, "50,40000,50")]
    [Says("What the ball weighs, kg. The heavier it is, the more it takes along before it stops: it breaks things by its own weight and speed.")]
    public float Mass { get; set; } = 6000f;

    /// <summary>How large it is, m.</summary>
    [Export(PropertyHint.Range, "0.1,2,0.05")]
    [Says("The ball's radius, m. A small one goes through, a large one takes a whole wall along.")]
    public float Radius { get; set; } = 0.9f;

    /// <summary>How fast it goes, m/s.</summary>
    [Export(PropertyHint.Range, "5,90,1")]
    [Says("How fast it is thrown, m/s.")]
    public float Speed { get; set; } = 27f;

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        // (From under the camera and a way ahead of it, or it would fill the picture.)
        float ahead = Mathf.Min(5f + Radius * 2f, aim.From.DistanceTo(aim.Point) * 0.5f);
        var from = aim.From + aim.Way * ahead + Vector3.Down * (0.8f + Radius);
        from.Y = Mathf.Max(from.Y, Radius + 0.05f);
        var ball = new RigidBody3D { Name = "Ball", Mass = Mass };
        ball.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Radius } });
        ball.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = Radius, Height = 2f * Radius, RadialSegments = 64, Rings = 32 }, MaterialOverride = ToolLooks.Iron });
        ball.AddChild(new RuptureStriker());
        Hears(ball);
        // (Thrown to arrive there: the drop on the way is made up for.)
        float time = aim.Point.DistanceTo(from) / Speed;
        Thrown.Throw(ball, from, (aim.Point - from) / Mathf.Max(time, 0.02f) + Vector3.Up * (gravity * 0.5f * time), Life);
    }

    // Its blows are heard, no more than a few a second.
    void Hears(RigidBody3D ball)
    {
        ulong told = 0;
        (ball.ContactMonitor, ball.MaxContactsReported) = (true, 4);
        ball.BodyEntered += _ =>
        {
            float hard = Mathf.Clamp(ball.LinearVelocity.Length() / 24f, 0f, 1f);
            if (hard < 0.08f || Time.GetTicksMsec() - told < 180) return;
            told = Time.GetTicksMsec();
            In.Common.Sounds.Play("ball_hit", ball.GlobalPosition, hard * 0.8f);
        };
    }
}
