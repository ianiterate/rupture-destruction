using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// A row of towers and one blow. A wrecking ball strikes the first near its top; it goes over against the second, which pushes the third, and
/// so on. The scene holds one baked tower, and this script stands copies of it beside it, which share its shapes.
/// </summary>
public partial class DominoDemo : DemoStage
{
    const float BallRadius = 1.1f, Away = 12f, BreaksRound = 1.5f;      // m
    const double BallLife = 12.0;                                       // s

    readonly List<RuptureBuilding> row = new();
    RigidBody3D ball;

    /// <summary>How many towers stand in the row.</summary>
    [Export] public int Count { get; set; } = 6;

    /// <summary>From the middle of one tower to the middle of the next, m. Too far apart they fall past each other.</summary>
    [Export] public float Apart { get; set; } = 8.1f;

    /// <summary>What the wrecking ball weighs, kg.</summary>
    [Export] public float BallMass { get; set; } = 20000f;

    /// <summary>How fast it comes, m/s.</summary>
    [Export] public float BallSpeed { get; set; } = 14f;

    /// <summary>How high it strikes, as a share of the tower's height: lower down it takes a harder blow.</summary>
    [Export(PropertyHint.Range, "0.1,0.95")] public float StrikesAt { get; set; } = 0.85f;

    /// <inheritdoc />
    protected override string Keys => "1  Strike the first tower with a wrecking ball\n2  The same, with push_share at 0\n3  Put them back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Standing: {Standing} of {row.Count} towers";

    /// <summary>How many of the towers still stand.</summary>
    public int Standing => row.Count(tower => tower.StandingShare > 0.5f);

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        var first = Thing<RuptureBuilding>();
        row.Add(first);
        for (int i = 1; i < Count; i++)
        {
            var next = (RuptureBuilding)first.Duplicate();
            next.Structure = first.Structure;       // (one bake for them all)
            next.Position += Vector3.Right * (i * Apart);
            AddChild(next);
            row.Add(next);
        }
    }

    /// <summary>Sends the ball against the first tower.</summary>
    /// <param name="share">How much of the push of a falling tower counts on the next: 1 all of it, 0 none.</param>
    public void Strike(float share)
    {
        if (Standing < row.Count) RuptureBuilding.RestoreAll();
        foreach (var tower in row) tower.Set("push_share", share);
        if (IsInstanceValid(ball)) ball.QueueFree();
        var box = row[0].WorldBounds;
        ball = Ball(new Vector3(box.Position.X - Away, box.Position.Y + box.Size.Y * StrikesAt, box.GetCenter().Z), BallRadius, BallMass, Steel, BallLife);
        ball.GravityScale = 0f;     // (it hangs from a crane that is not shown, until it strikes)
        ball.LinearVelocity = Vector3.Right * BallSpeed;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (IsInstanceValid(ball) && ball.GravityScale <= 0f && ball.GlobalPosition.X + BallRadius >= row[0].WorldBounds.Position.X) Meet(row[0]);
    }

    // The ball meets the wall: it gives the tower its push, and falls.
    void Meet(RuptureBuilding tower)
    {
        var way = ball.LinearVelocity;
        // This is the whole of it: where it strikes, no weight, and its momentum over the time a blow counts.
        tower.Loaded(ball.GlobalPosition, 0f, BallMass * way / tower.BlowTime);
        tower.Break(ball.GlobalPosition, BreaksRound, way * 0.3f);
        ball.GravityScale = 1f;
        ball.LinearVelocity = way * -0.1f;
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) Strike(1f);
        if (key == 2) Strike(0f);
        if (key == 3) RuptureBuilding.RestoreAll();
    }
}
