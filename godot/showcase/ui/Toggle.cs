using Godot;

namespace Rupture.Showcase;

/// <summary>A switch that slides from off to on.</summary>
public partial class Toggle : BaseButton
{
    float share = -1f;    // how far it has slid; before it was ever seen, less than nothing

    /// <inheritdoc />
    public override void _Ready()
    {
        ToggleMode = true;
        FocusMode = FocusModeEnum.All;
        CustomMinimumSize = new Vector2(50f, 26f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float to = ButtonPressed ? 1f : 0f;
        if (Mathf.IsEqualApprox(share, to)) return;
        share = share < 0f ? to : Mathf.MoveToward(share, to, (float)Clock.Real(delta) * 9f);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (share < 0f) share = ButtonPressed ? 1f : 0f;
        var all = new Rect2(0f, (Size.Y - 26f) / 2f, 50f, 26f);
        DrawStyleBox(Look.Passing(Look.Faint(0.2f).Lerp(Look.Orange, share), 13), all);
        DrawCircle(all.Position + new Vector2(Mathf.Lerp(13f, 37f, Mathf.SmoothStep(0f, 1f, share)), 13f), 10f, Look.Cream, true, -1f, true);
        if (!HasFocus()) return;
        DrawArc(all.Position + new Vector2(13f, 13f), 15.5f, Mathf.Pi / 2f, Mathf.Pi * 1.5f, 24, Look.Cream, 2f, true);
        DrawArc(all.Position + new Vector2(37f, 13f), 15.5f, -Mathf.Pi / 2f, Mathf.Pi / 2f, 24, Look.Cream, 2f, true);
        foreach (float y in new[] { -2.5f, 28.5f }) DrawLine(all.Position + new Vector2(13f, y), all.Position + new Vector2(37f, y), Look.Cream, 2f, true);
    }
}
