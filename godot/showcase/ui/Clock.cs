using Godot;

namespace Rupture.Showcase;

/// <summary>The time on the wall, which goes on as fast when the scene runs in slow motion: what is on screen moves by it.</summary>
static class Clock
{
    /// <summary>How long a frame took on the wall, s.</summary>
    /// <param name="delta">How long it took in the scene.</param>
    internal static double Real(double delta) => Engine.TimeScale > 1e-4 ? delta / Engine.TimeScale : 1.0 / 60.0;
}
