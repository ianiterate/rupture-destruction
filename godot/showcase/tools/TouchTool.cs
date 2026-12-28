using Godot;

namespace Rupture.Showcase;

/// <summary>A ball that breaks whatever it reaches, with nothing to strike it: how a scripted event brings something down.</summary>
public partial class TouchTool : HandTool
{
    readonly RuptureTouch touch = new() { Name = "Touch", Enabled = false };
    readonly MeshInstance3D ball = new() { Mesh = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 48, Rings = 24 }, MaterialOverride = ToolLooks.Ghost, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };

    /// <inheritdoc />
    internal override string Title => "Touch";

    /// <inheritdoc />
    internal override string Hint => "Hold: whatever its ball reaches breaks";

    /// <inheritdoc />
    protected override GodotObject Works => touch;

    /// <inheritdoc />
    protected override string[] First => ["radius", "energy", "push", "every"];

    /// <inheritdoc />
    public override void _Ready()
    {
        touch.Set("radius", 0.8f);
        AddChild(touch);
        touch.AddChild(ball);
    }

    /// <inheritdoc />
    internal override void Point(in Aim aim)
    {
        ball.Visible = aim.Met;
        ball.Scale = Vector3.One * touch.Get("radius").AsSingle();
        touch.GlobalPosition = aim.Point;
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step) => touch.Enabled = aim.Met;

    /// <inheritdoc />
    internal override void Let() => touch.Enabled = false;

    /// <inheritdoc />
    internal override void Away() => ball.Visible = false;
}
