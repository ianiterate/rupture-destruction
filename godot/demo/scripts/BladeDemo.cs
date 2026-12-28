using Godot;

namespace Rupture.Demo;

/// <summary>
/// Cutting. Key 1 moves a <see cref="RuptureSaw"/> through the scene, and it slices every object it passes through along its plane.
/// Key 2 slices what is under the mouse from code with <see cref="RuptureObject.SliceMet"/>.
/// </summary>
public partial class BladeDemo : DemoStage
{
    const float MostTilt = 25f, Apart = 0.5f;      // degrees, m/s

    RuptureSaw blade;
    Vector3 home;
    bool running;

    /// <summary>Where the blade's pass ends. It starts where it stands in the scene.</summary>
    [Export] public Vector3 PassTo { get; set; } = new(8f, 1.7f, 0f);

    /// <summary>The blade's speed, m/s.</summary>
    [Export] public float Speed { get; set; } = 5f;

    /// <inheritdoc />
    protected override string Keys => "1  Run the blade through\n2  Slice what is under the mouse, from code\n3  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Cuts made by the blade: {blade.Cuts}";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        blade = Thing<RuptureSaw>();
        home = blade.Position;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!running) return;
        blade.Position = blade.Position.MoveToward(PassTo, Speed * (float)delta);
        if (blade.Position.IsEqualApprox(PassTo)) Park();
    }

    void Park()
    {
        running = false;
        blade.Position = home;
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1 && !running) running = true;
        if (key == 2 && UnderMouse(out var point, out _, out var body)) Slice(body, point);
        if (key == 3) { Park(); RuptureObject.RestoreAll(); }
    }

    // Tilted a little, so no two cuts are alike. The two parts are there a frame or two later, and each can be sliced again.
    static void Slice(Rid body, Vector3 point)
    {
        var tilt = new Vector3(Mathf.DegToRad((float)GD.RandRange(-MostTilt, MostTilt)), 0f, Mathf.DegToRad((float)GD.RandRange(-MostTilt, MostTilt)));
        var plane = new Plane(Basis.FromEuler(tilt) * Vector3.Up, point);
        RuptureObject.SliceMet(body, plane, Apart);
    }
}
