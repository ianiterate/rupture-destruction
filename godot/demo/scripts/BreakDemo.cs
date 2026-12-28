using Godot;

namespace Rupture.Demo;

/// <summary>
/// Breakable objects struck by slugs: the Column, Glass, Animated, Patterns and Bridge scenes. Each object is a mesh under a
/// <see cref="RuptureObject"/>; a slug is a body with a <see cref="RuptureStriker"/>. Key 1 breaks them from code, key 2 puts all back.
/// </summary>
public partial class BreakDemo : DemoStage
{
    const float Push = 6f;      // m/s

    /// <summary>What sets the objects apart, shown under the keys.</summary>
    [Export(PropertyHint.MultilineText)] public string About { get; set; } = "";

    /// <inheritdoc />
    protected override string Keys => "Click  Fire a slug at the mouse\n1  Break them all from code\n2  Put them back";

    /// <inheritdoc />
    protected override string Status => About;

    /// <inheritdoc />
    protected override void Act(int key)
    {
        // Struck in its middle, from the camera's side: the pieces near that point are thrown with the speed given.
        if (key == 1) foreach (var one in Things<RuptureObject>()) one.Break(MiddleOf(one), Ahead * Push);
        if (key == 2) RuptureObject.RestoreAll();
    }
}
