using Godot;

namespace Rupture.Showcase;

/// <summary>The choices of the menu: picture, sound, and the whole screen.</summary>
public partial class ChoicesPanel : GridContainer
{
    static readonly string[] pictures = ["Low", "Medium", "High"];

    readonly PickRow picture = new() { Names = pictures, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    readonly Track volume = new() { MinValue = 0.0, MaxValue = 1.0, Step = 0.01, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    readonly Toggle full = new() { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
    Choices choices;

    /// <inheritdoc />
    public override void _Ready()
    {
        Columns = 2;
        AddThemeConstantOverride("h_separation", 26);
        AddThemeConstantOverride("v_separation", 14);
        foreach (var (name, what) in new (string, Control)[] { ("Picture", picture), ("Sound", volume), ("Full screen", full) })
        {
            AddChild(Look.Say(name, 24, Look.Faint(0.8f)));
            AddChild(what);
        }

        picture.Picked += which => choices.Picture = (Picture)which;
        volume.ValueChanged += to => { if (choices != null) choices.Volume = (float)to; };
        full.Toggled += on => choices.Full = on;
    }

    /// <summary>Shows how they stand.</summary>
    /// <param name="now">They.</param>
    internal void Show(Choices now)
    {
        choices = now;
        picture.Mark((int)now.Picture);
        volume.SetValueNoSignal(now.Volume);
        full.SetPressedNoSignal(now.Full);
        volume.QueueRedraw();
    }
}
