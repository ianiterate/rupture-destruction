using Godot;

namespace Rupture.Showcase;

/// <summary>Something loose that never breaks: a drum, a weight. When all is put back it goes back to where it stood.</summary>
public partial class Loose : RigidBody3D
{
    Transform3D home;

    /// <inheritdoc />
    public override void _Ready() => (home, PhysicsInterpolationMode) = (Transform, PhysicsInterpolationModeEnum.On);

    /// <summary>Puts it back.</summary>
    internal void Home()
    {
        (Transform, LinearVelocity, AngularVelocity) = (home, Vector3.Zero, Vector3.Zero);
        ResetPhysicsInterpolation();
    }
}
