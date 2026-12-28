using Godot;

namespace Rupture.Showcase;

/// <summary>A fire that stays where it is: Rupture's heat, and how it looks.</summary>
public partial class Torch : Node3D
{
    readonly Fire look;
    readonly Hum roar = new("fire", 0.45f) { Fade = 0.5f };

    /// <summary>Initializes a new instance of the <see cref="Torch"/> class.</summary>
    public Torch() : this(1f) { }

    /// <summary>Initializes a new instance of the <see cref="Torch"/> class.</summary>
    /// <param name="wide">How wide its fire is, m.</param>
    internal Torch(float wide) => look = new Fire { Wide = wide };

    /// <summary>The heat.</summary>
    internal RuptureFlame Flame { get; } = new() { Name = "Flame", Enabled = false };

    /// <summary>Whether it burns.</summary>
    internal bool Burns
    {
        get => Flame.Enabled;
        set => (Flame.Enabled, look.Burns, roar.Strength) = (value, value, value ? 1f : 0f);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(Flame);
        AddChild(look);
        AddChild(roar);
    }
}
