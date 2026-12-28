using Godot;

namespace Rupture.Showcase;

/// <summary>Everything that is drawn over the hall while a chapter is played.</summary>
public partial class Screen : CanvasLayer
{
    const float Edge = 40f;

    readonly Control all = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    readonly RewindSign sign = new();
    readonly Cross cross = new() { Visible = false };
    readonly Label meter = Look.Say("", 17, Look.Faint(0.8f));
    readonly HBoxContainer below = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    readonly ColorRect blind = new() { Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };
    double told;
    float share, panels = 1f;

    /// <summary>The chapters.</summary>
    internal ChapterList List { get; } = new();

    /// <summary>The options.</summary>
    internal OptionsPanel Options { get; } = new();

    /// <summary>The tools.</summary>
    internal ToolBar Tools { get; } = new();

    /// <summary>Time.</summary>
    internal TimeBar Time { get; } = new();

    /// <summary>The recording, for the chapter that is about it.</summary>
    internal ReplayBar Replay { get; } = new() { Visible = false };

    /// <summary>The title.</summary>
    internal Title Title { get; } = new();

    /// <summary>The menu.</summary>
    internal Menu Menu { get; } = new();

    /// <summary>How dark the hall is behind the title, 0 to 1.</summary>
    internal float Blind { get => blind.Color.A; set => blind.Color = new Color(0.03f, 0.03f, 0.035f, value); }

    /// <summary>Whether it is shown. (H hides it, for a picture.)</summary>
    internal bool Shown { get; set; } = true;

    /// <summary>Someone aims: there is a cross in the middle, and what is there to be clicked at is gone.</summary>
    internal bool Aims { get => cross.Visible; set => cross.Visible = value; }

    /// <summary>Whether someone types in it.</summary>
    internal bool IsTyping => all.GetViewport().GuiGetFocusOwner() is LineEdit;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(new Clicks());
        all.Theme = Look.Theme;
        all.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(all);
        all.AddChild(List);
        all.AddChild(below);
        below.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        (below.OffsetLeft, below.OffsetRight, below.OffsetTop, below.OffsetBottom) = (Edge + 8f, -Edge, -260f, -34f);
        below.AddThemeConstantOverride("separation", 16);
        Tools.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        Time.SizeFlagsVertical = Replay.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        Tools.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        below.AddChild(Tools);
        below.AddChild(Replay);
        below.AddChild(Time);
        all.AddChild(Options);
        Options.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.RightWide);
        (Options.OffsetLeft, Options.OffsetRight, Options.OffsetTop, Options.OffsetBottom) = (-Edge - 392f, -Edge, Edge, -148f);
        all.AddChild(sign);
        all.AddChild(cross);
        all.AddChild(meter);
        meter.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        (meter.OffsetLeft, meter.OffsetRight, meter.OffsetTop) = (-215f, 215f, 10f);
        meter.AddThemeStyleboxOverride("normal", Look.Box(new Color(Look.Pane, 0.55f), 9, 12f, 4f));
        meter.HorizontalAlignment = HorizontalAlignment.Center;
        all.Modulate = Colors.Transparent;
        AddChild(blind);
        blind.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var one in new Control[] { Title, Menu }) AddChild(one);
    }

    /// <summary>Shows that time runs backwards; null: it does not.</summary>
    /// <param name="moment">How far it is from the start, s.</param>
    internal void Rewinds(float? moment) => sign.Tell(moment);

    /// <summary>Shows how the chapter goes, and what it costs.</summary>
    /// <param name="chapter">The chapter's own line.</param>
    internal void Tell(string chapter)
    {
        double now = Godot.Time.GetTicksMsec();
        if (now - told < 200.0) return;
        told = now;
        List.Tell(chapter);
        var loop = RuptureLoop.Instance;
        double frames = Engine.GetFramesPerSecond();
        meter.Text = $"{frames:0} frames a second     Rupture {loop?.StepTime ?? 0.0:0.0} ms     physics {loop?.PhysicsTime ?? 0.0:0.0} ms";
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        share = Mathf.MoveToward(share, Shown && !Title.Open ? 1f : 0f, (float)Clock.Real(delta) * 5f);
        all.Modulate = new Color(1f, 1f, 1f, share);
        all.Visible = share > 0f;
        panels = Mathf.MoveToward(panels, Aims ? 0f : 1f, (float)Clock.Real(delta) * 4f);
        foreach (var one in new CanvasItem[] { List, Options, Time, Replay }) one.Modulate = new Color(1f, 1f, 1f, panels);
        Tools.Fade(panels);
    }
}
