using System;
using Godot;
using Rupture.Baked;

namespace Rupture.Demo;

/// <summary>
/// A twelve-storey tower of columns, floor plates, wall panels and glass. A wrecking ball thrown through it takes out a band of its columns
/// and what stands above comes down; two demolition charges inside it take out the storeys round them and the rest falls; or it is brought
/// down on command, and put back.
/// </summary>
public partial class TowerDemo : DemoStage
{
    const double BallLife = 15.0;       // s

    static readonly float gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    RuptureBuilding building;
    DemoFlash flash;

    /// <summary>What the wrecking ball weighs, kg.</summary>
    [Export] public float BallMass { get; set; } = 60000f;

    /// <summary>The wrecking ball's radius, m.</summary>
    [Export] public float BallRadius { get; set; } = 1.4f;

    /// <summary>How fast it is thrown, m/s.</summary>
    [Export] public float BallSpeed { get; set; } = 32f;

    /// <summary>How long the collapse on command takes, s.</summary>
    [Export] public float Seconds { get; set; } = 2.5f;

    /// <summary>The energy of each of the two charges, J.</summary>
    [Export] public float ChargeEnergy { get; set; } = 2.4e8f;

    /// <inheritdoc />
    protected override string Keys => "1  Throw a wrecking ball at the mouse\n2  Bring it down from the bottom up\n3  Bring it down from the top\n4  Put it back\n5  Set off two demolition charges inside it\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Standing: {building.StandingShare:P0}";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        building = Thing<RuptureBuilding>();
        flash = new DemoFlash();
        AddChild(flash);
    }

    /// <summary>Throws a wrecking ball from the camera at a point.</summary>
    /// <param name="target">The point, in the world.</param>
    public void ThrowAt(Vector3 target)
    {
        var from = View.GlobalPosition + (target - View.GlobalPosition).Normalized() * (BallRadius + 1f);
        var ball = Ball(from, BallRadius, BallMass, Steel, BallLife);
        // (Thrown to arrive there: the drop on the way is made up for.)
        float time = target.DistanceTo(from) / Math.Max(1f, BallSpeed);
        ball.LinearVelocity = (target - from) / time + Vector3.Up * (gravity * 0.5f * time);
    }

    /// <summary>
    /// Sets off two charges inside the tower, low down and below its middle. They take out the storeys round them, and what stands above
    /// falls because nothing holds it up any more.
    /// </summary>
    public void Charge()
    {
        var box = building.WorldBounds;
        var foot = box.GetCenter() with { Y = box.Position.Y + box.Size.Y * 0.15f };
        RuptureBuilding.Blast(foot, ChargeEnergy);
        RuptureBuilding.Blast(foot + Vector3.Up * (box.Size.Y * 0.28f), ChargeEnergy);
        flash.At(foot + Vector3.Back * (box.Size.Z * 0.5f + 1.5f));
    }

    /// <inheritdoc />
    protected override void Aim(Vector3 point) => ThrowAt(point);

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) ThrowAt(UnderMouse());
        if (key == 2) building.Collapse(1f, Seconds, CollapseOrder.BottomUp, 1);
        if (key == 3) building.Collapse(1f, Seconds, CollapseOrder.TopDown, 1);
        if (key == 4) RuptureBuilding.RestoreAll();
        if (key == 5) Charge();
    }
}
