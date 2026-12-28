using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>A laser: it cuts what it is drawn across, and heats what it rests on.</summary>
public partial class LaserTool : HandTool
{
    readonly Beam beam = new();
    readonly Hum hum = new("laser", 0.5f);
    Rid on;
    Vector3 first, last;    // the ways it pointed as it came onto the thing it is on, and now
    Vector3 from;
    bool shines;

    /// <inheritdoc />
    internal override string Title => "Laser";

    /// <inheritdoc />
    internal override string Hint => "Hold and draw it across: cut";

    /// <inheritdoc />
    protected override string[] First => [nameof(Width), nameof(Temperature), nameof(HeatRadius), nameof(Apart)];

    /// <summary>How wide its cut is, m.</summary>
    [Export(PropertyHint.Range, "0.01,1,0.01")]
    [Says("How wide the cut through a building is, m. Its pieces were cut beforehand, so at least one layer of them goes.")]
    public float Width { get; set; } = 0.06f;

    /// <summary>How hot it is.</summary>
    [Export(PropertyHint.Range, "0,4000,50")]
    [Says("How hot it makes what it rests on, °C. Steel softens from 400 and melts from 1400. 0: it only cuts.")]
    public float Temperature { get; set; } = 2200f;

    /// <summary>How far round it heats, m.</summary>
    [Export(PropertyHint.Range, "0.1,2,0.05")]
    [Says("How far round the point it meets the heat reaches, m.")]
    public float HeatRadius { get; set; } = 0.5f;

    /// <summary>How fast parts come apart, m/s.</summary>
    [Export(PropertyHint.Range, "0,4,0.1")]
    [Says("The speed the two parts of a sliced object are pushed apart with, m/s.")]
    public float Apart { get; set; } = 0.5f;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(beam);
        AddChild(hum);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        (shines, on) = (false, default);
        In.Common.Sounds.Play("laser_start", aim.Point, 0.4f);
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        // (It comes from beside the camera, and cuts as seen from there.)
        from = aim.From + aim.Way.Cross(Vector3.Up).Normalized() * 0.5f + Vector3.Down * 0.4f;
        var way = (aim.Point - from).Normalized();
        beam.On(from + way * 1.6f, aim.Point, aim.Side, 0.05f, aim.Met);
        (hum.GlobalPosition, hum.Strength) = (aim.Point, aim.Met ? 1f : 0.55f);
        if (!shines) last = way;
        shines = true;
        float reach = aim.From.DistanceTo(aim.Point) + 30f;
        foreach (var one in In.FindChildren("*", "", true, false).OfType<RuptureBuilding>()) one.Slice(from, last, way, reach, Width);
        if (aim.Body != on) { Part(way); (on, first) = (aim.Body, way); }
        last = way;
        if (aim.Met && Temperature > 0f) RuptureFlame.At(aim.Point, HeatRadius, Temperature, step);
    }

    // It has gone across the thing it was on: that is in two now.
    void Part(Vector3 way)
    {
        if (!on.IsValid || first.AngleTo(way) < 0.004f) return;
        var across = first.Cross(way).Normalized();
        RuptureObject.SliceMet(on, new Plane(across, from), Apart);
    }

    /// <inheritdoc />
    internal override void Let()
    {
        if (shines)
        {
            Part(last);
            In.Common.Sounds.Play("laser_stop", hum.GlobalPosition, 0.35f);
        }

        hum.Strength = 0f;
        (shines, on) = (false, default);
        beam.Off();
    }
}
