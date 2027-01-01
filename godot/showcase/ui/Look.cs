using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>What everything on screen is drawn with: three colours, two weights of one typeface, and the theme made of them.</summary>
static class Look
{
    internal static readonly Color Ink = new("17181b"), Cream = new("f1ece2"), Orange = new("f04a1a");

    /// <summary>What panels stand on: ink that lets a little of the scene through.</summary>
    internal static readonly Color Pane = new(0.075f, 0.079f, 0.09f, 0.93f);

    static readonly Dictionary<string, Font> fonts = new();
    static readonly Dictionary<(Color, int, float, float), StyleBoxFlat> boxes = new();
    static readonly Dictionary<int, StyleBoxFlat> rings = new();
    static readonly ImageTexture none = new();
    static Theme theme;

    /// <summary>No box at all.</summary>
    internal static readonly StyleBoxEmpty Nothing = new();

    internal static Font Plain => Weight("SemiBold");

    internal static Font Heavy => Weight("ExtraBold");

    /// <summary>The theme that the root of the screen carries; everything under it follows.</summary>
    internal static Theme Theme => theme ??= Make();

    static Font Weight(string name)
    {
        if (!fonts.TryGetValue(name, out var font)) fonts[name] = font = GD.Load<Font>($"res://showcase/fonts/BarlowCondensed-{name}.ttf");
        return font;
    }

    /// <summary>Cream that lets this much of what is under it through.</summary>
    /// <param name="share">0 nothing of it, 1 solid.</param>
    internal static Color Faint(float share) => new(Cream, share);

    /// <summary>A filled box with round corners. Whoever asks for the same gets the same: do not change it.</summary>
    /// <param name="fill">Its colour.</param>
    /// <param name="round">The radius of its corners.</param>
    /// <param name="aside">Room left and right of what is in it.</param>
    /// <param name="above">Room above and below it.</param>
    internal static StyleBoxFlat Box(Color fill, int round, float aside = 0f, float above = 0f)
    {
        // (They are kept, not made anew for each button: a style that only Godot holds loses its C# half to .NET's garbage collector, on a thread of its
        // own, and when Godot hands it to another button just then, "Handle is not initialized" is the least that happens.)
        if (!boxes.TryGetValue((fill, round, aside, above), out var box)) boxes[(fill, round, aside, above)] = box = Passing(fill, round, aside, above);
        return box;
    }

    /// <summary>The same box, but one of its own: to draw with once, in a colour that fades.</summary>
    /// <param name="fill">Its colour.</param>
    /// <param name="round">The radius of its corners.</param>
    /// <param name="aside">Room left and right of what is in it.</param>
    /// <param name="above">Room above and below it.</param>
    internal static StyleBoxFlat Passing(Color fill, int round, float aside = 0f, float above = 0f)
    {
        var box = new StyleBoxFlat { BgColor = fill, ContentMarginLeft = aside, ContentMarginRight = aside, ContentMarginTop = above, ContentMarginBottom = above, AntiAliasingSize = 0.6f };
        box.SetCornerRadiusAll(round);
        return box;
    }

    /// <summary>The ring round what the keyboard or a controller is on.</summary>
    static StyleBoxFlat Ring(int round)
    {
        if (rings.TryGetValue(round, out var ring)) return ring;
        rings[round] = ring = Passing(Colors.Transparent, round);
        ring.DrawCenter = false;
        ring.BorderColor = Cream;
        ring.SetBorderWidthAll(2);
        ring.SetExpandMarginAll(2f);
        return ring;
    }

    /// <summary>A line of text.</summary>
    /// <param name="text">It.</param>
    /// <param name="size">How large.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="heavy">In the heavy weight.</param>
    internal static Label Say(string text, int size, Color colour, bool heavy = false)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", heavy ? Heavy : Plain);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", colour);
        return label;
    }

    static Theme Make()
    {
        var made = new Theme { DefaultFont = Plain, DefaultFontSize = 21 };
        Buttons(made, "Button");
        Buttons(made, "OptionButton");
        made.SetConstant("arrow_margin", "OptionButton", 12);
        Fields(made);
        Lists(made);
        Bars(made);
        return made;
    }

    static void Buttons(Theme made, string kind)
    {
        made.SetStylebox("normal", kind, Box(Faint(0.1f), 7, 14f, 5f));
        made.SetStylebox("hover", kind, Box(Faint(0.18f), 7, 14f, 5f));
        made.SetStylebox("pressed", kind, Box(Orange, 7, 14f, 5f));
        made.SetStylebox("hover_pressed", kind, Box(Orange.Lightened(0.1f), 7, 14f, 5f));
        made.SetStylebox("disabled", kind, Box(Faint(0.05f), 7, 14f, 5f));
        made.SetStylebox("focus", kind, Ring(8));
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) made.SetColor(state, kind, Cream);
        made.SetColor("font_disabled_color", kind, Faint(0.35f));
    }

    static void Fields(Theme made)
    {
        made.SetStylebox("normal", "LineEdit", Box(Faint(0.09f), 7, 12f, 5f));
        made.SetStylebox("focus", "LineEdit", Ring(8));
        made.SetColor("font_color", "LineEdit", Cream);
        made.SetColor("font_placeholder_color", "LineEdit", Faint(0.5f));
        made.SetColor("caret_color", "LineEdit", Orange);
        made.SetColor("selection_color", "LineEdit", new Color(Orange, 0.55f));
    }

    static void Lists(Theme made)
    {
        made.SetStylebox("panel", "PopupMenu", Box(new Color(Pane, 1f), 8, 8f, 8f));
        made.SetStylebox("hover", "PopupMenu", Box(Orange, 5));
        made.SetColor("font_color", "PopupMenu", Cream);
        made.SetColor("font_hover_color", "PopupMenu", Cream);
        made.SetConstant("v_separation", "PopupMenu", 8);
        made.SetConstant("item_start_padding", "PopupMenu", 8);
        made.SetConstant("item_end_padding", "PopupMenu", 12);
        foreach (string icon in new[] { "radio_checked", "radio_unchecked", "checked", "unchecked" }) made.SetIcon(icon, "PopupMenu", none);
    }

    static void Bars(Theme made)
    {
        made.SetStylebox("scroll", "VScrollBar", Box(Colors.Transparent, 3, 3f));
        made.SetStylebox("grabber", "VScrollBar", Box(Faint(0.2f), 3, 3f));
        made.SetStylebox("grabber_highlight", "VScrollBar", Box(Faint(0.4f), 3, 3f));
        made.SetStylebox("grabber_pressed", "VScrollBar", Box(Orange, 3, 3f));
        foreach (string part in new[] { "slider", "grabber_area", "grabber_area_highlight", "focus" }) made.SetStylebox(part, "HSlider", Nothing);
        foreach (string icon in new[] { "grabber", "grabber_highlight", "grabber_disabled", "tick" }) made.SetIcon(icon, "HSlider", none);
    }
}
