using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>The title, over the hall that is being furnished.</summary>
public partial class Title : Cover
{
    readonly Button enter = Large("Opening the hall", true), menu = Large("Settings"), leave = Large("Quit");
    readonly Label doing = Look.Say("", 22, Look.Faint(0.75f));
    readonly ColorRect line = new() { Color = Look.Faint(0.16f), CustomMinimumSize = new Vector2(620f, 5f) }, filled = new() { Color = Look.Orange };
    float share, shown;

    /// <summary>The hall is to be entered.</summary>
    internal event Action Entered;

    /// <summary>The menu is to be opened.</summary>
    internal event Action Menu;

    /// <summary>That was all.</summary>
    internal event Action Left;

    /// <summary>Whether the hall can be entered.</summary>
    internal bool IsReady => share >= 1f;

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        AddChild(Shade(0.72f));
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 0);
        AddChild(lines);
        lines.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        (lines.OffsetLeft, lines.OffsetTop, lines.OffsetBottom) = (130f, -330f, 330f);
        lines.AddChild(new Wordmark { High = 236 });
        Room(lines, 20f);
        lines.AddChild(Look.Say("Destruction for Godot", 50, Look.Cream, true));
        Room(lines, 8f);
        lines.AddChild(Look.Say("Thirteen bays and a shooting range. Break everything in them,\nand change every option while it falls.", 28, Look.Faint(0.82f)));
        Room(lines, 38f);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        foreach (var one in new[] { enter, menu, leave }) row.AddChild(one);
        lines.AddChild(row);
        Room(lines, 30f);
        lines.AddChild(line);
        line.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        line.AddChild(filled);
        Room(lines, 8f);
        lines.AddChild(doing);
        enter.Disabled = true;
        enter.Pressed += () => Entered?.Invoke();
        menu.Pressed += () => Menu?.Invoke();
        leave.Pressed += () => Left?.Invoke();
    }

    static void Room(Control under, float high) => under.AddChild(new Control { CustomMinimumSize = new Vector2(0f, high), MouseFilter = MouseFilterEnum.Ignore });

    /// <summary>Shows how far the hall is furnished.</summary>
    /// <param name="how">0 to 1.</param>
    /// <param name="what">What is being done.</param>
    internal void Tell(float how, string what)
    {
        if (IsReady) return;
        (share, doing.Text) = (how, what);
        if (!IsReady) return;
        (enter.Disabled, enter.Text) = (false, "Open the hall");
        if (Open) enter.GrabFocus();
    }

    /// <summary>It is gone back to.</summary>
    internal void Again()
    {
        Open = true;
        if (IsReady) enter.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        base._Process(delta);
        float time = (float)Clock.Real(delta);
        shown = Mathf.MoveToward(shown, share, time * 1.4f);
        filled.Size = new Vector2(line.Size.X * shown, line.Size.Y);
        // (Once it is full it has nothing more to say.)
        float there = Mathf.MoveToward(line.Modulate.A, shown >= 1f ? 0f : 1f, time * 1.5f);
        line.Modulate = doing.Modulate = new Color(1f, 1f, 1f, there);
    }
}
