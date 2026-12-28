using Godot;

namespace Rupture.Demo;

/// <summary>
/// A <see cref="RuptureTouch"/> is carried along a row of columns, and what its ball reaches breaks as it passes. Nothing strikes them: it is
/// how a scripted event, a creature or a cutscene brings things down along a path.
/// </summary>
public partial class ActivatorDemo : DemoStage
{
    RuptureTouch ball;
    Vector3 home;

    /// <summary>Where the ball's way ends. It starts where it stands in the scene.</summary>
    [Export] public Vector3 To { get; set; } = new(9f, 1.5f, 0f);

    /// <summary>How long that takes, s.</summary>
    [Export] public float Seconds { get; set; } = 3f;

    /// <inheritdoc />
    protected override string Keys => "1  Carry the activator along the row\n2  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Freed so far: {ball.Freed:0} kg";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        ball = Thing<RuptureTouch>();
        home = ball.Position;
        Park();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!ball.Enabled) return;
        ball.Position = ball.Position.MoveToward(To, home.DistanceTo(To) / Seconds * (float)delta);
        if (ball.Position.IsEqualApprox(To)) Park();
    }

    // Switched off, so nothing breaks until it is carried along.
    void Park()
    {
        ball.Enabled = false;
        ball.Position = home;
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) ball.Enabled = true;
        if (key == 2) { Park(); RuptureObject.RestoreAll(); }
    }
}
