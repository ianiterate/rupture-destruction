using Godot;

namespace Rupture.Showcase;

/// <summary>A light cannon for whoever walks: the rifle's bullet, fifteen times as heavy. It breaks pieces out of walls and bends steel.</summary>
public partial class CannonTool : RifleTool
{
    /// <summary>Initializes a new instance of the <see cref="CannonTool"/> class.</summary>
    public CannonTool() => (Calibre, BulletMass, MuzzleSpeed, RoundsPerMinute, Spread) = (0.035f, 0.6f, 420f, 190f, 0.25f);

    /// <inheritdoc />
    internal override string Title => "Cannon";

    /// <inheritdoc />
    private protected override (string Clip, float Loud) Sound => ("cannon", 0.55f);

    /// <inheritdoc />
    private protected override Grip Holds() => new()
    {
        Model = "cannon",
        Looks = [ToolLooks.Gun, ToolLooks.Rubber, ToolLooks.Paint],
        At = new Vector3(0.17f, -0.215f, -0.36f),
        Muzzle = new Vector3(0f, 0.036f, -0.81f),
        Kick = 1.6f,
        Push = 0.075f,
        Flare = 0.5f,
    };
}
