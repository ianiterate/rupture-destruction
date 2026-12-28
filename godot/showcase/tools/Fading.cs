using Godot;

namespace Rupture.Showcase;

/// <summary>Under something that was thrown: after a while it grows small and is gone.</summary>
public partial class Fading : Node
{
    const float Shrinks = 0.5f;     // s

    float age;

    /// <summary>How long it stays, s.</summary>
    internal float Life { get; init; } = 10f;

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        age += (float)delta;
        if (age < Life - Shrinks) return;
        float share = Mathf.Max(0.02f, (Life - age) / Shrinks);
        foreach (var one in GetParent().GetChildren()) if (one is MeshInstance3D look) look.Scale = Vector3.One * share;
        if (age >= Life) GetParent().QueueFree();
    }
}
