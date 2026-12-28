using Godot;

namespace Rupture.Showcase;

/// <summary>A small sign that can be pressed: put back, or open and closed.</summary>
public partial class Glyph : BaseButton
{
    /// <summary>What it shows.</summary>
    internal enum Sign
    {
        /// <summary>An arrow that turns back.</summary>
        Back,

        /// <summary>Points down when what is under it is open, to the side when it is closed.</summary>
        Fold,
    }

    /// <summary>What it shows.</summary>
    internal Sign Shows { get; init; }

    /// <summary>For Fold: whether it is open.</summary>
    internal bool Open { get; set; } = true;

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(20f, 22f);
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        var middle = Size / 2f;
        var colour = GetDrawMode() is DrawMode.Hover or DrawMode.Pressed ? Look.Cream : Look.Orange;
        if (Shows == Sign.Back)
        {
            DrawArc(middle, 6f, -Mathf.Pi * 0.75f, Mathf.Pi * 0.8f, 24, colour, 2f, true);
            var tip = middle + Vector2.FromAngle(-Mathf.Pi * 0.75f) * 6f;
            DrawColoredPolygon([tip + new Vector2(-4f, -3.5f), tip + new Vector2(4.5f, -2f), tip + new Vector2(-2.5f, 5f)], colour);
            return;
        }

        Vector2[] way = Open ? [new(-5f, -2.5f), new(0f, 2.5f), new(5f, -2.5f)] : [new(-2.5f, -5f), new(2.5f, 0f), new(-2.5f, 5f)];
        for (int i = 0; i < way.Length; i++) way[i] += middle;
        DrawPolyline(way, Look.Faint(0.7f), 2f, true);
    }
}
