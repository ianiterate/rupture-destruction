using Godot;

namespace Rupture.Demo;

/// <summary>
/// One baked building, breakable crates and a pane, and three ways to break them: a wrecking ball (a body on a crane's chain, with a
/// <see cref="RuptureStriker"/>), a gun that fires heavy slugs, and <see cref="RuptureBuilding.Blast"/> for an explosion.
/// </summary>
public partial class RuptureDemo : DemoStage
{
    RigidBody3D ball;
    Node3D chain, hook;
    DemoFlash flash;
    RuptureBuilding building;

    /// <summary>Energy of the explosion, J. (A rocket is a few MJ.)</summary>
    [Export] public float BlastEnergy { get; set; } = 6e6f;

    /// <inheritdoc />
    protected override string Keys => "1  Release the wrecking ball\n2 / click  Fire a slug at the mouse\n3  Explosion at the mouse\n4  Put everything back";

    /// <inheritdoc />
    protected override string Status => $"Standing: {building.StandingShare:P0} of the building";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        building = Thing<RuptureBuilding>();
        ball = GetNode<RigidBody3D>("Crane/WreckingBall");
        hook = GetNode<Node3D>("Crane/Hook");
        chain = GetNode<Node3D>("Crane/Chain");
        flash = new DemoFlash();
        AddChild(flash);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        // (The chain is a cylinder of one metre, stretched from the hook to the ball.)
        Vector3 from = hook.GlobalPosition, to = ball.GlobalPosition, along = to - from;
        chain.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Down, along.Normalized())) * Basis.FromScale(new Vector3(1f, along.Length(), 1f)), (from + to) * 0.5f);
        base._Process(delta);
    }

    /// <summary>Lets the wrecking ball swing into the building.</summary>
    public void ReleaseBall()
    {
        ball.Freeze = false;
        ball.Sleeping = false;
    }

    /// <summary>Sets off an explosion at a point.</summary>
    /// <param name="at">Where, in the world.</param>
    public void ExplodeAt(Vector3 at)
    {
        RuptureBuilding.Blast(at, BlastEnergy);
        flash.At(at + Vector3.Up * 0.5f);
    }

    /// <inheritdoc />
    protected override void Aim(Vector3 point) => ExplodeAt(point);

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) ReleaseBall();
        if (key == 2) FireAt(UnderMouse());
        if (key == 3) ExplodeAt(UnderMouse());
        if (key == 4) RuptureLimits.RestoreAll();
    }
}
