using Godot;

namespace Rupture.Showcase;

/// <summary>Carves a shape out of what the mouse points at. The shape is shown there first.</summary>
public partial class CarveTool : HandTool
{
    static readonly Mesh[] shapes = [.. CarveShapes.All()];

    readonly RuptureCarver carver = new() { Name = "Carver" };
    readonly MeshInstance3D shape = new() { Mesh = shapes[0], MaterialOverride = ToolLooks.Ghost, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    int which;

    /// <inheritdoc />
    internal override string Title => "Carve";

    /// <inheritdoc />
    internal override string Hint => "Click: cut its shape out. E: another shape";

    /// <inheritdoc />
    protected override GodotObject Works => carver;

    /// <inheritdoc />
    protected override string[] First => ["mode", "off_the_frame", "cut_buildings"];

    /// <inheritdoc />
    public override void _Ready()
    {
        carver.Set("hide_in_play", false);
        carver.AddChild(shape);
        AddChild(carver);
        shape.Visible = false;
    }

    /// <inheritdoc />
    internal override void Point(in Aim aim)
    {
        shape.Visible = aim.Met;
        if (aim.Met) carver.GlobalTransform = new Transform3D(Mathf.Abs(aim.Side.Y) > 0.99f ? Basis.Identity : new Basis(new Quaternion(Vector3.Up, aim.Side)), aim.Point);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        Point(aim);
        if (aim.Met) carver.Cut();
    }

    /// <inheritdoc />
    internal override void Turn()
    {
        which = (which + 1) % shapes.Length;
        shape.Mesh = shapes[which];
    }

    /// <inheritdoc />
    internal override void Away() => shape.Visible = false;
}
