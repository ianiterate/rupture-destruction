using Godot;

namespace Rupture.Demo;

/// <summary>The light of an explosion: a flash that is gone in a third of a second.</summary>
public partial class DemoFlash : OmniLight3D
{
    const float Lasts = 0.35f, Brightest = 60f;     // s

    float left;

    /// <summary>It flashes at a point.</summary>
    /// <param name="point">Where, in the world.</param>
    public void At(Vector3 point)
    {
        GlobalPosition = point;
        left = Lasts;
    }

    /// <inheritdoc />
    public override void _Ready() => (OmniRange, LightColor, Visible) = (40f, new Color(1f, 0.8f, 0.5f), false);

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        left -= (float)delta;
        Visible = left > 0f;
        LightEnergy = Mathf.Max(0f, left / Lasts) * Brightest;
    }
}
