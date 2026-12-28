using Godot;

namespace Rupture.Showcase;

/// <summary>The cross in the middle of the view of whoever walks and aims: four strokes and a dot, light with a dark edge so that it shows on anything.</summary>
public partial class Cross : Control
{
    static readonly (Rect2 Stroke, Color Colour)[] strokes =
    [
        (new(-19f, -2f, 12f, 4f), Look.Cream), (new(7f, -2f, 12f, 4f), Look.Cream), (new(-2f, -19f, 4f, 12f), Look.Cream), (new(-2f, 7f, 4f, 12f), Look.Cream), (new(-2f, -2f, 4f, 4f), Look.Orange),
    ];

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        foreach (var (stroke, colour) in strokes)
        {
            DrawRect(stroke, new Color(0.05f, 0.05f, 0.06f, 0.75f));
            DrawRect(stroke.Grow(-1f), colour);
        }
    }
}
