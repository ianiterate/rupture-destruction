using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>What was recorded, as a line to draw along: any moment of it can be seen, forwards, slowly and backwards.</summary>
public partial class ReplayBar : PanelContainer
{
    const float Slow = 0.25f;

    readonly Label says = Look.Say("", 22, Look.Cream);
    readonly Track track = new() { MinValue = 0.0, MaxValue = 1.0, Step = 0.001, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    bool tells;     // it moves by itself, not by the mouse

    /// <summary>Plays it at this speed; below 0 backwards.</summary>
    internal event Action<float> Play;

    /// <summary>Shows this moment, s from its start.</summary>
    internal event Action<float> Seek;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 14, 22f, 9f));
        CustomMinimumSize = new Vector2(520f, 86f);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 4);
        AddChild(lines);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 6);
        lines.AddChild(top);
        says.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(says);
        top.AddChild(TimeBar.Small("Backwards", () => Play?.Invoke(-1f)));
        top.AddChild(TimeBar.Small("Slowly", () => Play?.Invoke(Slow)));
        top.AddChild(TimeBar.Small("Play", () => Play?.Invoke(1f)));
        lines.AddChild(track);
        track.FocusMode = FocusModeEnum.None;
        track.ValueChanged += to => { if (!tells) Seek?.Invoke((float)to); };
    }

    /// <summary>Shows how it stands with the recording.</summary>
    /// <param name="replay">The recorder.</param>
    internal void Tell(RuptureReplay replay)
    {
        float length = replay.Duration;
        tells = true;
        track.MaxValue = Mathf.Max(0.01, length);
        track.Value = replay.IsPlaying ? replay.Moment : length;
        tells = false;
        track.QueueRedraw();
        if (replay.IsPlaying) says.Text = $"{replay.Moment:0.0} of {length:0.0} s";
        else says.Text = replay.IsRecording ? $"Recording  {length:0.0} s" : $"Recorded  {length:0.0} s";
    }
}
