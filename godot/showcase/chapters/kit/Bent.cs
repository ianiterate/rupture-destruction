using Godot;

namespace Rupture.Showcase;

/// <summary>
/// A long thing that bends is also struck as it is bent. Rupture changes only what is drawn of a body with a RuptureDentable, which is enough for a
/// drum. A post that falls over and lies on its bend would sink into the floor with it: here its collision shape follows what is seen.
/// </summary>
public partial class Bent : Node
{
    Mesh last;

    /// <summary>What is seen of it.</summary>
    internal MeshInstance3D Drawn { get; init; }

    /// <summary>What is struck of it.</summary>
    internal CollisionShape3D Solid { get; init; }

    /// <inheritdoc />
    public override void _Ready() => ProcessPriority = 100;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        // (With each dent the node is given another mesh; put back, it has its first one again.)
        if (ReferenceEquals(last, Drawn.Mesh)) return;
        last = Drawn.Mesh;
        Solid.Shape = last.CreateConvexShape();
    }
}
