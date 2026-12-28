#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>On top of a flame and of something that melts in the inspector: what the heat does to what it reaches, and a slider that shows it.</summary>
[Tool]
public partial class HeatPanel : VBoxContainer
{
    const double SaysEvery = 0.4;       // s

    readonly HSlider slider = new() { MinValue = 0, MaxValue = HeatPreview.Longest, Step = 0.5, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    readonly Label time = new() { CustomMinimumSize = new Vector2(48f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    double since;

    /// <summary>The flame, or what melts.</summary>
    public Node3D About { get; set; }

    /// <summary>What shows it.</summary>
    public HeatPreview Preview { get; set; }

    /// <summary>What it says of the heat.</summary>
    public string Says => says.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        var row = new HBoxContainer { TooltipText = "Shows in the 3D view what the scene's flames have done after this many seconds: meltable objects sag and melt, and a baked building's parts are coloured by the strength they have left, red nothing. Nothing in the scene changes. The game does not have to run." };
        slider.Value = Preview.Seconds;
        slider.ValueChanged += seconds => Preview.Show((float)seconds);
        row.AddChild(new Label { Text = "Preview heat" });
        row.AddChild(slider);
        row.AddChild(time);
        foreach (var one in new Control[] { row, says, new HSeparator() }) AddChild(one);
        Say();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < SaysEvery || !IsInstanceValid(About) || !About.IsInsideTree()) return;
        since = 0;
        Say();
    }

    void Say()
    {
        slider.SetValueNoSignal(Preview.Seconds);
        time.Text = Preview.IsWorking ? "..." : $"{Preview.Seconds:0.#} s";
        var all = Preview.Describe(About);
        if (About is RuptureMeltable one && Preview.MeltedOf(one) is >= 0f and var melted) all.Insert(0, $"Melted in the preview: {melted * 100f:0}%.");
        if (all.Count == 0) all.Add(About is RuptureFlame ? "It reaches nothing that heat does anything to: a baked RuptureBuilding, a RuptureObject or a RuptureMeltable." : "No RuptureFlame that is switched on reaches it.");
        if (About is RuptureFlame { Enabled: false }) all.Insert(0, "It is switched off. While it is selected, the preview shows what it does once it is on.");
        says.Text = string.Join("\n", all);
    }
}
#endif
