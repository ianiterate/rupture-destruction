using Godot;

namespace Rupture.Showcase;

/// <summary>Something that lies over the whole screen and comes and goes softly: the title and the menu.</summary>
public abstract partial class Cover : Control
{
    /// <summary>Whether it is there.</summary>
    internal bool Open { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Theme = Look.Theme;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Modulate, Visible) = (Colors.Transparent, false);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float share = Mathf.MoveToward(Modulate.A, Open ? 1f : 0f, (float)Clock.Real(delta) * 5f);
        Modulate = new Color(1f, 1f, 1f, share);
        Visible = share > 0f;
        // (What is on its way out can no longer be pressed.)
        MouseFilter = Open ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        MouseBehaviorRecursive = Open ? MouseBehaviorRecursiveEnum.Inherited : MouseBehaviorRecursiveEnum.Disabled;
    }

    /// <summary>Dark from the left, so that what is written there is read against anything.</summary>
    /// <param name="wide">Over how much of the screen, 0 to 1.</param>
    private protected static TextureRect Shade(float wide)
    {
        var dark = new Color(0.05f, 0.052f, 0.06f);
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = new Gradient { Offsets = [0f, 0.45f, 1f], Colors = [new Color(dark, 0.94f), new Color(dark, 0.72f), new Color(dark, 0f)] } },
            StretchMode = TextureRect.StretchModeEnum.Scale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        shade.AnchorRight = wide;
        return shade;
    }

    /// <summary>A large button.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="first">The one that is meant to be pressed.</param>
    private protected static Button Large(string text, bool first = false)
    {
        var made = new Button { Text = text, MouseDefaultCursorShape = CursorShape.PointingHand, CustomMinimumSize = new Vector2(0f, 62f), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        made.AddThemeFontOverride("font", Look.Heavy);
        made.AddThemeFontSizeOverride("font_size", 30);
        made.AddThemeStyleboxOverride("normal", Look.Box(first ? Look.Orange : Look.Faint(0.12f), 11, 30f, 9f));
        made.AddThemeStyleboxOverride("hover", Look.Box(first ? Look.Orange.Lightened(0.14f) : Look.Faint(0.24f), 11, 30f, 9f));
        made.AddThemeStyleboxOverride("disabled", Look.Box(Look.Faint(0.08f), 11, 30f, 9f));
        return made;
    }
}
