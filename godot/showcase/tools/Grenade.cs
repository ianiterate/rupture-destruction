using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>A grenade in flight: what happens on the first thing it touches, happens once.</summary>
public partial class Grenade : RigidBody3D
{
    const float Before = 0.1f;      // m off what it touched

    /// <summary>What happens there.</summary>
    internal Action<Vector3> Met { get; set; }

    /// <inheritdoc />
    public override void _Ready() => (ContactMonitor, MaxContactsReported, ContinuousCd) = (true, 4, true);

    /// <inheritdoc />
    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        if (Met == null || state.GetContactCount() == 0) return;
        var at = state.GetContactLocalPosition(0) + state.GetContactLocalNormal(0) * Before;
        var then = Met;
        Met = null;
        // (Nothing may break in the middle of a physics step.)
        Callable.From(() => then(at)).CallDeferred();
        QueueFree();
    }
}
