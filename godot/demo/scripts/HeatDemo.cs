using Godot;

namespace Rupture.Demo;

/// <summary>
/// The heat scene: a fire under a steel frame, and a beam, a bracket, a column and a ball that sag and melt. Hold the mouse button
/// for a hot laser.
/// </summary>
public partial class HeatDemo : DemoStage
{
    RuptureFlame fire;
    RuptureBuilding building;

    /// <summary>How hot the laser is, degrees C.</summary>
    [Export] public float Laser { get; set; } = 2500f;

    /// <summary>How far round the point it meets the laser heats, m.</summary>
    [Export] public float LaserRadius { get; set; } = 0.8f;

    /// <inheritdoc />
    protected override string Keys => "1  Light a fire under the steel frame\n2  Heat the beam, the bracket, the column and the ball\n3  Put all fires out\n4  Put everything back\nHold the mouse button  A hot laser";

    /// <inheritdoc />
    protected override string Status => $"Hottest part of the frame: {building.Hottest:0} degrees";

    /// <inheritdoc />
    protected override bool ClickFires => false;

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        fire = GetNode<RuptureFlame>("Fire");
        building = GetNode<RuptureBuilding>("SteelFrame");
    }

    /// <summary>Lights the torches of the single objects or puts them out.</summary>
    /// <param name="on">Whether they burn.</param>
    void Torches(bool on)
    {
        foreach (var child in GetChildren()) if (child is RuptureFlame torch && torch != fire) torch.Enabled = on;
    }

    // The laser is this one call, each physics step.
    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (Held && UnderMouse(out var point, out _, out _)) RuptureFlame.At(point, LaserRadius, Laser, (float)delta);
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) fire.Enabled = true;
        if (key == 2) Torches(true);
        if (key >= 3) { fire.Enabled = false; Torches(false); }
        if (key == 4) RuptureLimits.RestoreAll();
    }
}
