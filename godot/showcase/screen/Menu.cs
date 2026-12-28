using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>The menu: go on, the choices, all keys, and the way out.</summary>
public partial class Menu : Cover
{
    static readonly (string Key, string Does)[] keys =
    [
        ("Left button", "Use the tool"), ("Right button", "Turn the view"), ("Wheel", "Nearer and farther"), ("W A S D", "Move the view, or drive"), ("1 to 0", "Take up a tool"),
        ("E", "Turn the saw, another shape to carve"), ("Q", "Slow motion"), ("Space", "Stop time"), ("T", "Rewind"), ("R", "Put everything back"),
        ("F", "The view as it was"), ("H", "Hide all of this, for a picture"), ("Page Up, Page Down", "Another chapter"), ("Esc", "This menu"),
    ];

    readonly ChoicesPanel choices = new();
    readonly Button on = Large("Go on", true), title = Large("To the title"), leave = Large("Quit");

    /// <summary>It is closed.</summary>
    internal event Action Closed;

    /// <summary>Back to the title.</summary>
    internal event Action Title;

    /// <summary>That was all.</summary>
    internal event Action Left;

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        var dark = new ColorRect { Color = new Color(0.05f, 0.052f, 0.06f, 0.66f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(dark);
        dark.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var middle = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var pane = new PanelContainer();
        pane.AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 20, 54f, 44f));
        middle.AddChild(pane);
        var halves = new HBoxContainer();
        halves.AddThemeConstantOverride("separation", 84);
        pane.AddChild(halves);
        halves.AddChild(Choose());
        halves.AddChild(Keys());
        on.Pressed += () => Closed?.Invoke();
        title.Pressed += () => Title?.Invoke();
        leave.Pressed += () => Left?.Invoke();
    }

    VBoxContainer Choose()
    {
        var lines = new VBoxContainer { CustomMinimumSize = new Vector2(440f, 0f) };
        lines.AddThemeConstantOverride("separation", 34);
        lines.AddChild(new Wordmark { High = 76 });
        lines.AddChild(choices);
        lines.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        foreach (var one in new[] { on, title, leave }) row.AddChild(one);
        lines.AddChild(row);
        return lines;
    }

    static GridContainer Keys()
    {
        var made = new GridContainer { Columns = 2 };
        made.AddThemeConstantOverride("h_separation", 30);
        made.AddThemeConstantOverride("v_separation", 11);
        foreach (var (key, does) in keys)
        {
            var name = Look.Say(key, 23, Look.Orange.Lightened(0.15f), true);
            name.HorizontalAlignment = HorizontalAlignment.Right;
            made.AddChild(name);
            made.AddChild(Look.Say(does, 23, Look.Cream));
        }

        return made;
    }

    /// <summary>Opens it.</summary>
    /// <param name="now">How the choices stand.</param>
    /// <param name="atTitle">Over the title, which there is no way back to then.</param>
    internal void Show(Choices now, bool atTitle)
    {
        choices.Show(now);
        (title.Visible, on.Text) = (!atTitle, atTitle ? "Done" : "Go on");
        Open = true;
        on.GrabFocus();
    }
}
