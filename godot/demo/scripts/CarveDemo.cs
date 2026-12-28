using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// Cutting with a shape. Key 1 puts a <see cref="RuptureCarver"/> where the mouse points, going into the surface, and calls
/// <see cref="RuptureCarver.Cut()"/>: a hole of its shape is carved out of whatever it reaches. Key 2 takes the next shape. What is left
/// can be carved, sliced or broken again.
/// </summary>
public partial class CarveDemo : DemoStage
{
    RuptureCarver[] shapes;
    int shape;

    /// <inheritdoc />
    protected override string Keys => "1  Carve a hole at the mouse\n2  Next shape\n3  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Shape: {shapes[shape].Name}. Cuts made: {shapes.Sum(one => one.Cuts)}";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        shapes = Things<RuptureCarver>().ToArray();
        Take(0);
    }

    void Take(int next)
    {
        shape = next % shapes.Length;
        for (int i = 0; i < shapes.Length; i++) shapes[i].Visible = i == shape;
    }

    /// <summary>Carves the shape out of whatever is at a point, its long side going straight in.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="side">The way the surface faces there.</param>
    /// <returns>How many things were cut.</returns>
    public int CarveAt(Vector3 point, Vector3 side)
    {
        var cutter = shapes[shape];
        cutter.GlobalPosition = point;
        cutter.Quaternion = new Quaternion(Vector3.Up, side.IsEqualApprox(Vector3.Up) ? Vector3.Up : -side);
        return cutter.Cut();
    }

    /// <inheritdoc />
    protected override void Aim(Vector3 point) => CarveAt(point, Vector3.Back);

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1 && UnderMouse(out var point, out var side, out _)) CarveAt(point, side);
        if (key == 2) Take(shape + 1);
        if (key == 3) RuptureLimits.RestoreAll();
    }
}
