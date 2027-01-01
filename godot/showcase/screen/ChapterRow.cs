using Godot;

namespace Rupture.Showcase;

/// <summary>A chapter in the list: its number and its name, on orange when it is the one that is played.</summary>
public partial class ChapterRow : BaseButton
{
    const float High = 34f;

    float lit;

    /// <summary>Its number, from 1.</summary>
    internal int Number { get; init; }

    /// <summary>Its name.</summary>
    internal string Title { get; init; }

    /// <summary>Whether it is played now.</summary>
    internal bool Here { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(236f, High);
        MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float to = Here ? 1f : 0f;
        if (IsHovered() || HasFocus()) to = Mathf.Max(to, 0.18f);
        if (Mathf.IsEqualApprox(lit, to)) return;
        lit = Mathf.MoveToward(lit, to, (float)Clock.Real(delta) * 7f);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (lit > 0f) DrawStyleBox(Look.Passing(lit > 0.2f ? new Color(Look.Orange, lit) : Look.Faint(lit * 0.7f), 6), new Rect2(0f, 0f, 236f, High));
        float line = High / 2f + 8f;
        DrawString(Look.Heavy, new Vector2(14f, line), $"{Number:00}", HorizontalAlignment.Left, -1f, 24, Look.Faint(Mathf.Lerp(0.5f, 1f, lit)));
        DrawString(Look.Plain, new Vector2(54f, line), Title, HorizontalAlignment.Left, -1f, 24, Look.Faint(Mathf.Lerp(0.88f, 1f, lit)));
    }
}
