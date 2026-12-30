using Godot;

namespace Rupture.Showcase;

/// <summary>A whirlwind that stands where the mouse points and goes along with it.</summary>
public partial class TwisterTool : HandTool
{
    const float Follows = 7f;   // m/s

    readonly RuptureTwister twister = new() { Name = "Twister", Enabled = false };
    readonly TwisterLook look = new();
    readonly Hum howl = new("wind", 0.8f) { Fade = 0.8f, PitchScale = 0.8f };

    /// <inheritdoc />
    internal override string Title => "Twister";

    /// <inheritdoc />
    internal override string Hint => "Hold: a whirlwind that follows the mouse";

    /// <inheritdoc />
    protected override GodotObject Works => twister;

    /// <inheritdoc />
    protected override string[] First => ["radius", "swirl", "lift", "pull", "height", "eye", "heaviest"];

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(twister);
        twister.AddChild(look);
        twister.AddChild(howl);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim) => twister.GlobalPosition = aim.Point with { Y = 0f };

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        twister.Enabled = look.Blows = true;
        howl.Strength = 1f;
        twister.GlobalPosition = twister.GlobalPosition.MoveToward(aim.Point with { Y = 0f }, Follows * step);
        look.Fit(twister.Get("radius").AsSingle(), twister.Get("height").AsSingle(), twister.Get("swirl").AsSingle());
    }

    /// <inheritdoc />
    internal override void Let()
    {
        twister.Enabled = look.Blows = false;
        howl.Strength = 0f;
    }
}
