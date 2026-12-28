using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A whirlwind: what is loose in its column is swung round its upright (Y) axis, drawn in and lifted. What stands is not moved.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureTwister : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureTwister"/> class.</summary>
    public RuptureTwister() : base(new RuptureVortex()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureVortex>();

    /// <summary>How many loose bodies it moves now.</summary>
    public int Holding => (Component as RuptureVortex)?.Holding ?? 0;

    private protected override void Draw(ToolOutline lines)
    {
        var column = (RuptureVortex)Asked;
        Godot.Vector3 up = Godot.Vector3.Up * column.height, right = Godot.Vector3.Right * column.radius, back = Godot.Vector3.Back * column.radius;
        for (int ring = 0; ring < 3; ring++) lines.Circle(up * (ring * 0.5f), right, back);
        foreach (var side in new[] { right, -right, back, -back }) lines.Line(side, side + up);
    }
}
