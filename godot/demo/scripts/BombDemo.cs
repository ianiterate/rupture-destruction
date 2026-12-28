using Godot;

namespace Rupture.Demo;

/// <summary>
/// Explosions. Key 1 sets off the <see cref="RuptureCharge"/> in the scene, whose settings say how far it reaches and that the wall shields
/// what stands behind it. Key 2 is the same from code, at the mouse, with <see cref="RuptureBuilding.Blast"/>.
/// </summary>
public partial class BombDemo : DemoStage
{
    float freed;

    /// <summary>Energy of the blast at the mouse, J. (A rocket is a few MJ.)</summary>
    [Export] public float BlastEnergy { get; set; } = 3e6f;

    /// <inheritdoc />
    protected override string Keys => "1  Set off the bomb (the wall shields the column behind it)\n2  Explosion at the mouse\n3  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => freed > 0f ? $"The last blast broke {freed:0} kg free" : "";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        Thing<RuptureCharge>().Exploded += mass => freed = mass;
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) Thing<RuptureCharge>().Explode();
        if (key == 2) freed = RuptureBuilding.Blast(UnderMouse() + Vector3.Up * 0.3f, BlastEnergy);
        if (key == 3) RuptureLimits.RestoreAll();
    }
}
