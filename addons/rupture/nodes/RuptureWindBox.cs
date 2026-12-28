using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Wind in a box: what is loose inside it is pushed along its forward (-Z) axis, with gusts. What stands is not moved.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureWindBox : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureWindBox"/> class.</summary>
    public RuptureWindBox() : base(new RuptureWind()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureWind>();

    /// <summary>How many loose bodies it moves now.</summary>
    public int Pushing => (Component as RuptureWind)?.Pushing ?? 0;

    private protected override void Draw(ToolOutline lines)
    {
        lines.per = Godot.Vector3.One;      // (it grows with its node)
        var size = ((RuptureWind)Asked).size.G.Abs();
        lines.Box(size);
        lines.Arrow(size.Z * 0.5f);
    }
}
