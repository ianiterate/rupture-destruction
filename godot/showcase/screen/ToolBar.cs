using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>Below: the tools of the chapter, and over them how the one in hand is used and what the chapter can do by itself.</summary>
public partial class ToolBar : VBoxContainer
{
    readonly PanelContainer bar = new() { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
    readonly HBoxContainer tools = new(), deeds = new();
    readonly Label hint = Look.Say("", 20, Look.Cream);
    readonly List<ToolButton> buttons = new();

    /// <summary>The buttons for what the chapter does by itself are gone while someone aims.</summary>
    /// <param name="to">How much of them is seen, 0 to 1.</param>
    internal void Fade(float to) => deeds.Modulate = new Color(1f, 1f, 1f, to);

    /// <summary>A tool was chosen.</summary>
    internal event Action<int> Chosen;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 10);
        Alignment = AlignmentMode.End;
        tools.AddThemeConstantOverride("separation", 4);
        deeds.AddThemeConstantOverride("separation", 8);
        bar.AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 14, 10f, 10f));
        bar.AddChild(tools);
        // (Dark behind it, or it could not be read on the pale floor.)
        hint.AddThemeStyleboxOverride("normal", Look.Box(new Color(Look.Pane, 0.72f), 6, 12f, 3f));
        hint.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        AddChild(deeds);
        AddChild(hint);
        AddChild(bar);
    }

    /// <summary>Shows a chapter's tools and deeds.</summary>
    /// <param name="box">The tools.</param>
    /// <param name="chapter">The chapter.</param>
    internal void Serve(Toolbox box, Chapter chapter)
    {
        foreach (var one in tools.GetChildren()) one.QueueFree();
        foreach (var one in deeds.GetChildren()) one.QueueFree();
        buttons.Clear();
        for (int i = 0; i < box.Hand.Count; i++)
        {
            int which = i;
            var made = new ToolButton { Key = $"{(i + 1) % 10}", Title = box.Hand[i].Title, Here = box.Hand[i] == box.Now };
            made.Pressed += () => Chosen?.Invoke(which);
            tools.AddChild(made);
            buttons.Add(made);
        }

        foreach (var deed in chapter.Deeds) deeds.AddChild(Button(deed));
        deeds.Visible = chapter.Deeds.Count > 0;
        bar.Visible = box.Hand.Count > 0;
        Mark(box);
    }

    static Button Button(Deed deed)
    {
        var made = new Button { Text = deed.Name, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, CustomMinimumSize = new Vector2(0f, 40f) };
        made.AddThemeStyleboxOverride("normal", Look.Box(Look.Pane, 9, 16f, 5f));
        made.AddThemeStyleboxOverride("hover", Look.Box(Look.Pane.Lightened(0.14f), 9, 16f, 5f));
        made.Pressed += deed.Do;
        return made;
    }

    /// <summary>Shows which one is in hand.</summary>
    /// <param name="box">The tools.</param>
    internal void Mark(Toolbox box)
    {
        for (int i = 0; i < buttons.Count; i++) buttons[i].Here = box.Hand[i] == box.Now;
    }

    /// <summary>Says how the one in hand is used.</summary>
    /// <param name="how">In a few words.</param>
    internal void Tell(string how) => hint.Text = how;
}
