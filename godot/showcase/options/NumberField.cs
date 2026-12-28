using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>A number that can be typed: "2.5", "10 s", "6M". What makes no sense is put back to what it was.</summary>
public partial class NumberField : LineEdit
{
    Func<double, string> says = Numbers.Read;
    double value;

    /// <summary>A number was typed.</summary>
    internal event Action<double> Typed;

    /// <summary>Makes one.</summary>
    /// <param name="says">How the number is written while nobody types.</param>
    internal static NumberField Of(Func<double, string> says)
    {
        var field = new NumberField { says = says, Alignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(84f, 0f), ExpandToTextLength = true, SelectAllOnFocus = true, ContextMenuEnabled = false };
        field.AddThemeStyleboxOverride("normal", Look.Box(Colors.Transparent, 5, 6f, 1f));
        field.AddThemeFontOverride("font", Look.Heavy);
        return field;
    }

    /// <summary>Shows a number, unless one is being typed.</summary>
    internal void Show(double now)
    {
        value = now;
        if (!HasFocus()) Text = says(now);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        TextSubmitted += _ => ReleaseFocus();
        FocusEntered += () => AddThemeStyleboxOverride("normal", Look.Box(Look.Faint(0.14f), 5, 6f, 1f));
        FocusExited += Take;
    }

    /// <inheritdoc />
    public override void _GuiInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel")) return;
        Text = says(value);
        AcceptEvent();
        ReleaseFocus();
    }

    void Take()
    {
        AddThemeStyleboxOverride("normal", Look.Box(Colors.Transparent, 5, 6f, 1f));
        // (Left as it was shown, it is not rounded to what was shown.)
        if (Text != says(value) && Numbers.Hear(Text, out double typed)) Typed?.Invoke(typed);
        Text = says(value);
    }
}
