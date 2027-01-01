using Godot;

namespace Rupture.Showcase;

/// <summary>A tool on the bar: the number of its key, and its name.</summary>
public partial class ToolButton : BaseButton
{
    float lit;

    /// <summary>The key that takes it up.</summary>
    internal string Key { get; init; } = "";

    /// <summary>Its name.</summary>
    internal string Title { get; init; } = "";

    /// <summary>Whether it is in hand.</summary>
    internal bool Here { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Mathf.Max(92f, Look.Heavy.GetStringSize(Title, HorizontalAlignment.Left, -1f, 26).X + 34f), 66f);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusMode = FocusModeEnum.None;
        lit = Here ? 1f : 0f;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float to = Here ? 1f : 0f;
        if (IsHovered()) to = Mathf.Max(to, 0.18f);
        if (Mathf.IsEqualApprox(lit, to)) return;
        lit = Mathf.MoveToward(lit, to, (float)Clock.Real(delta) * 8f);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (lit > 0f) DrawStyleBox(Look.Passing(lit > 0.2f ? new Color(Look.Orange, lit) : Look.Faint(lit * 0.7f), 9), new Rect2(Vector2.Zero, Size));
        DrawString(Look.Heavy, new Vector2(11f, 20f), Key, HorizontalAlignment.Left, -1f, 17, Look.Faint(Mathf.Lerp(0.55f, 0.85f, lit)));
        DrawString(Look.Heavy, new Vector2(0f, 47f), Title, HorizontalAlignment.Center, Size.X, 26, Look.Cream);
    }
}
