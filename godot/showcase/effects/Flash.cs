using Godot;

namespace Rupture.Showcase;

/// <summary>A light that flares up and is gone.</summary>
public partial class Flash : OmniLight3D
{
    float left, lasts = 1f, strength;

    /// <inheritdoc />
    public override void _Ready() => (LightColor, Visible, ShadowEnabled, LightVolumetricFogEnergy) = (new Color(1f, 0.74f, 0.42f), false, false, 2f);

    /// <summary>It flares up.</summary>
    /// <param name="at">Where, in the world.</param>
    /// <param name="how">How bright.</param>
    /// <param name="reach">How far it is seen, m.</param>
    /// <param name="seconds">How long.</param>
    internal void At(Vector3 at, float how, float reach, float seconds)
    {
        GlobalPosition = at;
        (OmniRange, strength, lasts, left) = (reach, how, seconds, seconds);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        left -= (float)delta;
        Visible = left > 0f;
        if (Visible) LightEnergy = strength * (left / lasts) * (left / lasts);
    }
}
