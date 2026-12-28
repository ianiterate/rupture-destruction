using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>The left side: the name of it all, the chapters, and what the one that is played shows.</summary>
public partial class ChapterList : Control
{
    readonly List<ChapterRow> rows = new();
    readonly Label says = Look.Say("", 21, Look.Faint(0.82f)), status = Look.Say("", 21, Look.Orange.Lightened(0.2f), true);

    readonly LegendBar scale = new() { Visible = false };

    /// <summary>The menu is asked for.</summary>
    internal event Action Menu;

    /// <summary>One was chosen.</summary>
    internal event Action<int> Chosen;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        CustomMinimumSize = new Vector2(560f, 0f);
        AddChild(Shade());
        var lines = new VBoxContainer { Position = new Vector2(48f, 26f), MouseFilter = MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 2);
        AddChild(lines);
        lines.AddChild(Top());
        lines.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 14f), MouseFilter = MouseFilterEnum.Ignore });
        for (int i = 0; i < Chapters.All.Count; i++)
        {
            int which = i;
            var row = new ChapterRow { Number = i + 1, Title = Chapters.All[i].Name };
            row.Pressed += () => Chosen?.Invoke(which);
            lines.AddChild(row);
            rows.Add(row);
        }

        lines.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 16f), MouseFilter = MouseFilterEnum.Ignore });
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(330f, 0f);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        status.CustomMinimumSize = new Vector2(330f, 0f);
        lines.AddChild(says);
        lines.AddChild(status);
        lines.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f), MouseFilter = MouseFilterEnum.Ignore });
        lines.AddChild(scale);
    }

    // The name, and the way to the menu beside it.
    HBoxContainer Top()
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 26);
        row.AddChild(new Wordmark { High = 60 });
        var menu = TimeBar.Small("Menu  Esc", () => Menu?.Invoke());
        menu.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(menu);
        return row;
    }

    // (Dark behind it, so it is read against anything.)
    static TextureRect Shade()
    {
        var dark = new Color(0.05f, 0.052f, 0.06f);
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = new Gradient { Offsets = [0f, 0.3f, 0.6f, 1f], Colors = [new Color(dark, 0.9f), new Color(dark, 0.8f), new Color(dark, 0.45f), new Color(dark, 0f)] } },
            StretchMode = TextureRect.StretchModeEnum.Scale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        shade.OffsetRight = 640f;
        return shade;
    }

    /// <summary>A chapter is played.</summary>
    /// <param name="which">Which.</param>
    internal void Show(int which)
    {
        for (int i = 0; i < rows.Count; i++) rows[i].Here = i == which;
        says.Text = Chapters.All[which].Says;
        status.Text = "";
    }

    /// <summary>Says what the colours in it mean.</summary>
    /// <param name="legend">They; null for none.</param>
    internal void Explain(Legend legend) => scale.Show(legend);

    /// <summary>What is going on in it.</summary>
    /// <param name="line">In a line.</param>
    internal void Tell(string line) { if (status.Text != line) status.Text = line; }
}
