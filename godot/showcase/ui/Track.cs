using Godot;

namespace Rupture.Showcase;

/// <summary>A slider: a thin line, filled up to its knob.</summary>
public partial class Track : HSlider
{
    const float Knob = 8f, Line = 5f;

    /// <summary>Where a mark stands on it, for the value it had at the start; below its least: no mark.</summary>
    internal double Mark { get; set; } = double.MinValue;

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(80f, 22f);
        FocusMode = FocusModeEnum.All;
        Scrollable = false;     // (the wheel moves the list it is in)
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    float Along(double value) => Knob + (Size.X - 2f * Knob) * (float)Mathf.Clamp((value - MinValue) / Mathf.Max(1e-9, MaxValue - MinValue), 0.0, 1.0);

    /// <inheritdoc />
    public override void _Draw()
    {
        float y = Size.Y / 2f, at = Along(Value);
        DrawStyleBox(Look.Box(Look.Faint(0.18f), 3), new Rect2(0f, y - Line / 2f, Size.X, Line));
        DrawStyleBox(Look.Box(Look.Orange, 3), new Rect2(0f, y - Line / 2f, at, Line));
        if (Mark >= MinValue && !Mathf.IsEqualApprox(Mark, Value)) DrawRect(new Rect2(Along(Mark) - 1f, y - 6f, 2f, 12f), Look.Faint(0.55f));
        bool lit = HasFocus() || IsHovered();
        if (lit) DrawCircle(new Vector2(at, y), Knob + 4f, Look.Faint(0.22f), true, -1f, true);
        DrawCircle(new Vector2(at, y), Knob, Look.Cream, true, -1f, true);
    }

    bool IsHovered() => new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition());
}
