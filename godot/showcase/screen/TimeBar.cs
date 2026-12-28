using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>Beside the tools: how fast time goes, the rewind, and all of it put back.</summary>
public partial class TimeBar : PanelContainer
{
    const double Slowest = 0.05;

    readonly Label says = Look.Say("Full speed", 22, Look.Cream);
    readonly Track track = new() { MinValue = 0.0, MaxValue = 1.0, Step = 0.005, Value = 1.0, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The rewind was asked for.</summary>
    internal event Action Rewind;

    /// <summary>All of it is to be put back.</summary>
    internal event Action PutBack;

    /// <summary>How fast time goes: 1 as it is.</summary>
    internal double Speed
    {
        get => Math.Pow(Slowest, 1.0 - track.Value);
        set => track.Value = 1.0 - Math.Log(Math.Clamp(value, Slowest, 1.0)) / Math.Log(Slowest);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 14, 22f, 9f));
        CustomMinimumSize = new Vector2(440f, 86f);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 4);
        AddChild(lines);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 6);
        lines.AddChild(top);
        says.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(says);
        top.AddChild(Small("Rewind  T", () => Rewind?.Invoke()));
        top.AddChild(Small("Put back  R", () => PutBack?.Invoke()));
        lines.AddChild(track);
        track.ValueChanged += _ => Tell(false);
        track.FocusMode = FocusModeEnum.None;
    }

    /// <summary>A small button for a bar.</summary>
    /// <param name="name">What it says.</param>
    /// <param name="what">What it does.</param>
    internal static Button Small(string name, Action what)
    {
        var made = new Button { Text = name, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand };
        made.AddThemeStyleboxOverride("normal", Look.Box(Look.Faint(0.1f), 7, 12f, 3f));
        made.AddThemeStyleboxOverride("hover", Look.Box(Look.Faint(0.2f), 7, 12f, 3f));
        made.AddThemeStyleboxOverride("pressed", Look.Box(Look.Orange, 7, 12f, 3f));
        made.Pressed += what;
        return made;
    }

    /// <summary>Says how fast it goes.</summary>
    /// <param name="stands">Whether time stands still.</param>
    internal void Tell(bool stands)
    {
        double speed = Speed;
        if (stands) says.Text = "Paused";
        else if (speed > 0.985) says.Text = "Full speed";
        else says.Text = $"Slow motion  1/{(1.0 / speed < 3.0 ? $"{1.0 / speed:0.0}" : $"{1.0 / speed:0}")}";
    }
}
