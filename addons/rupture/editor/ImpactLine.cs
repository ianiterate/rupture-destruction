#if TOOLS
using System;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>In a building's inspector: what one of it coming down costs, in a line, and the way to the dock that says more.</summary>
[Tool]
public partial class ImpactLine : HBoxContainer
{
    const double LooksEvery = 1.0;      // s

    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    double since;
    (ulong, int, int, float) made;

    /// <summary>The building it is for.</summary>
    public RuptureBuilding Building { get; set; }

    /// <summary>Where more is said.</summary>
    internal ImpactDock Dock { get; set; }

    /// <summary>What it says.</summary>
    public string Says => says.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(says);
        var more = new Button { Text = "More", TooltipText = "Opens Rupture Impact on this building, to try other numbers.", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        more.Pressed += () => Dock?.Take(Building);
        AddChild(more);
        Say();
    }

    // (Counting looks through the scene: once in a while is enough.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < LooksEvery || !IsInstanceValid(Building)) return;
        since = 0;
        Say();
    }

    void Say()
    {
        var baked = Building.Structure?.Read();
        Visible = baked;
        if (!baked) return;
        int copies = Math.Max(1, RuptureImpact.CopiesInScene(Building, baked));
        var now = (Building.Structure.GetInstanceId(), baked.pieceCount, copies, RuptureImpact.MachineFactor);
        if (now == made) return;
        made = now;
        var report = RuptureImpact.Forecast(new ImpactPlan { baked = baked, copies = copies });
        string many = copies > 1 ? $" for the {copies} in the scene" : string.Empty;
        says.Text = $"Impact: one coming down adds about {ImpactText.Ms(report.FrameMs)} to a frame, {ImpactText.Ms(report.WorstFrameMs)} to the slowest. {ImpactText.Mb(report.MemoryMb)} of memory{many}. {ImpactText.Most(report)}";
        says.Modulate = Tint(report.Verdict);
    }

    /// <summary>The colour of a verdict: red for what misses the target, yellow for what stutters.</summary>
    internal static Color Tint(ImpactVerdict verdict) => verdict switch
    {
        ImpactVerdict.TooHeavy => new Color(1f, 0.5f, 0.45f),
        ImpactVerdict.Stutters => new Color(1f, 0.8f, 0.4f),
        _ => Colors.White,
    };
}
#endif
