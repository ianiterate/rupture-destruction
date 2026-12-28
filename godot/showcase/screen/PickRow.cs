using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>A few buttons in a row, of which one is chosen.</summary>
public partial class PickRow : HBoxContainer
{
    readonly List<Button> buttons = new();

    /// <summary>What there is to choose from.</summary>
    internal string[] Names { get; init; } = [];

    /// <summary>Another was chosen.</summary>
    internal event Action<int> Picked;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        var group = new ButtonGroup();
        for (int i = 0; i < Names.Length; i++)
        {
            int which = i;
            var made = new Button { Text = Names[i], ToggleMode = true, ButtonGroup = group, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseDefaultCursorShape = CursorShape.PointingHand };
            made.Pressed += () => Picked?.Invoke(which);
            AddChild(made);
            buttons.Add(made);
        }
    }

    /// <summary>Shows which one it is.</summary>
    /// <param name="which">Its place.</param>
    internal void Mark(int which) => buttons[which].SetPressedNoSignal(true);
}
