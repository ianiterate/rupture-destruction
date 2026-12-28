using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A flame, a furnace or a hot laser: whatever of a building it reaches gets hot, and what gets hot loses strength, bows and in the
/// end gives way. Put it where it burns, or give it a Range and it is a beam along its forward (-Z) axis.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureFlame : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureFlame"/> class.</summary>
    public RuptureFlame() : base(new RuptureHeater()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureHeater>();

    private protected override void Draw(ToolOutline lines)
    {
        // (Its beam as long as it may be: in play it ends at what it meets.)
        var heater = (RuptureHeater)Asked;
        var end = Godot.Vector3.Forward * Godot.Mathf.Max(heater.range, 0f);
        lines.warm = true;
        if (heater.range > 0f) lines.Line(Godot.Vector3.Zero, end);
        lines.Sphere(end, heater.radius * 0.5f);
        lines.Sphere(end, heater.radius, true);
    }

    /// <summary>Whether it reached anything in the last physics step.</summary>
    public bool Heating => Component is RuptureHeater { Heating: true };

    /// <summary>The middle of its heat, in the world: where it is, or where its beam ends.</summary>
    public Godot.Vector3 Point => Component is RuptureHeater heater ? heater.Point.G : GlobalPosition;

    /// <summary>Holds everything within reach of a point in a heat for a moment, without a node: in every physics step for a flame of your own, or once with some seconds for a flash.</summary>
    /// <param name="point">The middle, in the world.</param>
    /// <param name="radius">How far it reaches, m: full to half way, nothing at the edge.</param>
    /// <param name="temperature">How hot it is, degrees C. A wood fire is about 900, a welding flame 3000.</param>
    /// <param name="seconds">For how long.</param>
    /// <returns>How many buildings and objects it reached.</returns>
    public static int At(Godot.Vector3 point, float radius, float temperature, float seconds) => RuptureHeat.At(UnityEngine.Vector3.From(point), radius, temperature, seconds);
}
