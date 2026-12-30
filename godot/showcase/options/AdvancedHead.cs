using Godot;

namespace Rupture.Showcase;

/// <summary>The line under the main options that unfolds all others, and says how many there are.</summary>
public partial class AdvancedHead : Button
{
    readonly Glyph fold = new() { Shows = Glyph.Sign.Fold, Open = false, MouseFilter = MouseFilterEnum.Ignore };
    readonly Label count = Look.Say("", 19, Look.Faint(0.6f));

    /// <summary>Whether the others are shown. It stays so from chapter to chapter.</summary>
    internal bool Open
    {
        get => fold.Open;
        set => Turn(value);
    }

    void Turn(bool open)
    {
        fold.Open = open;
        fold.QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        (Text, Alignment, CustomMinimumSize) = ("Advanced", HorizontalAlignment.Left, new Vector2(0f, 40f));
        AddThemeFontOverride("font", Look.Heavy);
        AddChild(count);
        AddChild(fold);
        count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (count.OffsetRight, count.HorizontalAlignment, count.VerticalAlignment) = (-42f, HorizontalAlignment.Right, VerticalAlignment.Center);
        fold.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
        (fold.OffsetLeft, fold.OffsetRight, fold.OffsetTop, fold.OffsetBottom) = (-34f, -14f, -11f, 11f);
    }

    /// <summary>Says how many others there are.</summary>
    /// <param name="others">That many.</param>
    /// <param name="moved">How many of them were changed: they are not seen while it is folded.</param>
    internal void Tell(int others, int moved) => count.Text = moved == 0 ? $"{others} more" : $"{others} more, {moved} changed";
}
