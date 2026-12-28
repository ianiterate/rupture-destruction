#if TOOLS
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>The answer of the impact dock: the verdict, each number as it is and as it would be, and what to do about it.</summary>
[Tool]
public partial class ImpactTable : VBoxContainer
{
    /// <summary>Shows a forecast.</summary>
    /// <param name="now">As it is.</param>
    /// <param name="then">As it would be, or null if nothing about the cut was changed.</param>
    internal void Show(ImpactReport now, ImpactReport then)
    {
        Clear();
        var shown = then ?? now;
        var verdict = Say(ImpactText.Verdict(shown.Verdict) + "\n" + ImpactText.Most(shown));
        verdict.Modulate = ImpactLine.Tint(shown.Verdict);
        Say(ImpactText.Plan(shown));
        var grid = new GridContainer { Columns = then == null ? 2 : 3 };
        AddChild(grid);
        if (then != null) foreach (string head in new[] { string.Empty, "As it is", "Changed" }) Cell(grid, head, string.Empty);
        using var before = ImpactText.Rows(now).GetEnumerator();
        foreach (var (name, value, hint) in ImpactText.Rows(shown))
        {
            before.MoveNext();
            Cell(grid, name, hint);
            Cell(grid, before.Current.value, hint);
            if (then != null) Cell(grid, value, hint);
        }

        foreach (string line in shown.Advice) Say(line);
        Say(ImpactText.Basis(shown));
    }

    /// <summary>Nothing is shown.</summary>
    internal void Clear()
    {
        foreach (var one in GetChildren()) { RemoveChild(one); one.QueueFree(); }
    }

    Label Say(string text)
    {
        var line = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(line);
        return line;
    }

    static void Cell(GridContainer grid, string text, string hint)
        => grid.AddChild(new Label { Text = text, TooltipText = hint, MouseFilter = MouseFilterEnum.Stop, SizeFlagsHorizontal = SizeFlags.ExpandFill });
}
#endif
