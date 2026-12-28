using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>A bar of colours with what they mean at either end.</summary>
public partial class LegendBar : VBoxContainer
{
    const float Wide = 300f;

    readonly Label title = Look.Say("", 21, Look.Cream, true), least = Look.Say("", 18, Look.Faint(0.7f)), most = Look.Say("", 18, Look.Faint(0.7f));
    readonly TextureRect bar = new() { CustomMinimumSize = new Vector2(Wide, 12f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale };

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        AddThemeConstantOverride("separation", 4);
        AddChild(title);
        AddChild(bar);
        var ends = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        least.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        ends.AddChild(least);
        ends.AddChild(most);
        AddChild(ends);
    }

    /// <summary>Shows it, or nothing.</summary>
    /// <param name="legend">What the colours mean; null hides it.</param>
    internal void Show(Legend legend)
    {
        Visible = legend != null;
        if (legend == null) return;
        (title.Text, least.Text, most.Text) = (legend.Title, legend.Least, legend.Most);
        int last = legend.Colours.Count - 1;
        bar.Texture = new GradientTexture2D { Width = 256, Height = 8, Gradient = new Gradient { Offsets = Enumerable.Range(0, last + 1).Select(i => i / (float)last).ToArray(), Colors = legend.Colours.ToArray() } };
    }
}
