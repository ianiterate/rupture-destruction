using Godot;

namespace Rupture.Showcase;

/// <summary>Two arrows back and how far there is to go, while a recording runs backwards.</summary>
public partial class RewindSign : Control
{
    float? moment;
    float share;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-130f, 130f, 48f, 108f);
        Modulate = Colors.Transparent;
    }

    /// <summary>Shows it, or puts it away.</summary>
    /// <param name="at">How far it is from the start, s; null: nothing runs backwards.</param>
    internal void Tell(float? at)
    {
        if (at != null) moment = at;
        share = at != null ? 1f : 0f;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Process(double delta) => Modulate = new Color(1f, 1f, 1f, Mathf.MoveToward(Modulate.A, share, (float)Clock.Real(delta) * 6f));

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawStyleBox(Look.Box(Look.Pane, 12), new Rect2(Vector2.Zero, Size));
        foreach (float x in new[] { 26f, 46f }) DrawColoredPolygon([new Vector2(x, 30f), new Vector2(x + 18f, 18f), new Vector2(x + 18f, 42f)], Look.Orange);
        DrawString(Look.Heavy, new Vector2(80f, 40f), "REWIND", HorizontalAlignment.Left, -1f, 28, Look.Cream);
        DrawString(Look.Plain, new Vector2(172f, 40f), $"{moment ?? 0f:0.0} s", HorizontalAlignment.Left, -1f, 28, Look.Faint(0.7f));
    }
}
