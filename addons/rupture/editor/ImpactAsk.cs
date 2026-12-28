#if TOOLS
using System;
using Godot;

namespace Rupture.EditorSide;

/// <summary>The questions of the impact dock: a name before each, and under it what is filled in.</summary>
[Tool]
public partial class ImpactAsk : GridContainer
{
    /// <summary>One of the answers was changed.</summary>
    internal event Action Changed;

    /// <summary>Whether answers are filled in by the dock itself now, and nobody need be told.</summary>
    internal bool Filling { get; set; }

    /// <summary>Asks for a number.</summary>
    /// <param name="name">What it is called.</param>
    /// <param name="says">What it does.</param>
    /// <param name="least">The least it can be.</param>
    /// <param name="most">The most the arrows go to; more can be typed.</param>
    /// <param name="step">What one click on the arrows adds.</param>
    /// <param name="unit">Shown behind it.</param>
    internal SpinBox Number(string name, string says, double least, double most, double step, string unit = "")
    {
        var box = new SpinBox { MinValue = least, MaxValue = most, Step = step, AllowGreater = true, Format = unit.Length > 0 ? $"%s {unit}" : "" };
        box.ValueChanged += _ => Tell();
        return Row(name, says, box);
    }

    /// <summary>Asks for one of a few.</summary>
    internal OptionButton Choice(string name, string says, string[] of)
    {
        var box = new OptionButton();
        foreach (string one in of) box.AddItem(one);
        box.ItemSelected += _ => Tell();
        return Row(name, says, box);
    }

    /// <summary>Asks yes or no.</summary>
    internal CheckBox Whether(string name, string says)
    {
        var box = new CheckBox();
        box.Toggled += _ => Tell();
        return Row(name, says, box);
    }

    T Row<T>(string name, string says, T box)
        where T : Control
    {
        Columns = 2;
        AddChild(new Label { Text = name, TooltipText = says, MouseFilter = MouseFilterEnum.Stop, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        box.TooltipText = says;
        box.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(box);
        return box;
    }

    void Tell()
    {
        if (!Filling) Changed?.Invoke();
    }
}
#endif
