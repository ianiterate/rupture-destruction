using Godot;

namespace Rupture.Showcase;

/// <summary>A burner: a fire where the mouse points, for as long as the button is held.</summary>
public partial class FlameTool : HandTool
{
    readonly RuptureFlame flame = new() { Name = "Flame", Enabled = false };
    readonly Fire look = new() { Wide = 1.1f };
    readonly Hum roar = new("fire", 0.6f);

    /// <inheritdoc />
    internal override string Title => "Flame";

    /// <inheritdoc />
    internal override string Hint => "Hold: heat it";

    /// <inheritdoc />
    protected override GodotObject Works => flame;

    /// <inheritdoc />
    protected override string[] First => ["temperature", "radius", "speed"];

    /// <inheritdoc />
    public override void _Ready()
    {
        flame.Set("temperature", 1500f);
        flame.Set("radius", 2f);
        flame.Set("speed", 2f);
        AddChild(flame);
        flame.AddChild(look);
        flame.AddChild(roar);
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        flame.GlobalPosition = aim.Point + aim.Side * 0.1f;
        flame.Enabled = look.Burns = aim.Met;
        roar.Strength = aim.Met ? 1f : 0f;
    }

    /// <inheritdoc />
    internal override void Let()
    {
        flame.Enabled = look.Burns = false;
        roar.Strength = 0f;
    }
}
