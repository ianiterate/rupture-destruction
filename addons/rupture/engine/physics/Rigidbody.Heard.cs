using System.Runtime.CompilerServices;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>What the physics engine says of a body, and what it is told when the body comes into the scene.</summary>
public sealed partial class Rigidbody
{
    // The physics engine says where it is now, how fast it goes and what it touches.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void Heard(PhysicsDirectBodyState3D state)
    {
        if (Time.StandsStill || isGone || (still && !host.theirs) || !gameObject.activeInHierarchy) return;
        asleep = state.Sleeping;
        var t = state.Transform;
        Vector3 comWas = worldCenterOfMass;
        var turnWas = transform.rotation;
        var move = Between.From(transform);
        transform.Follow(Vector3.From(t.Origin), Quaternion.From(t.Basis.GetRotationQuaternion()));
        var speedWas = velocity;
        velocity = Vector3.From(state.LinearVelocity); spin = Vector3.From(state.AngularVelocity);
        if (!asleep) PushedOut(comWas, turnWas);
        // (One of the game's own Godot itself draws between two steps, and what is on it goes by that.)
        if (!host.theirs) Between.To(move);
        if (asleep) return;     // (what it lies on it still touches)
        Contacts.Read(this, state, velocity - speedWas - Physics.gravity * Time.fixedDeltaTime);
    }

    // Two things that are into each other are pushed apart by the engine at once, as far as it takes. A tower that comes loose from
    // its stump would jump off it. So no faster than maxDepenetrationVelocity: what goes past that is taken back, and
    // it stays in touch with what it rests on.
    void PushedOut(Vector3 comWas, Quaternion turnWas)
    {
        if (maxDepenetrationVelocity <= 0f) return;
        float dt = Time.fixedDeltaTime, most = maxDepenetrationVelocity * dt;
        Vector3 moved = velocity * dt, pushed = worldCenterOfMass - comWas - moved;
        float far = pushed.magnitude;
        if (far <= most * 1.05f) return;
        float turns = spin.magnitude, part = most / far;
        var turned = turns > 1e-5f ? Quaternion.AngleAxis(turns * dt * Mathf.Rad2Deg, spin / turns) * turnWas : turnWas;
        var turn = Quaternion.Slerp(turned, transform.rotation, part);
        transform.Follow(comWas + moved + pushed * part - turn * Vector3.Scale(balance, transform.lossyScale), turn);
        PS.BodySetState(host.rid, PS.BodyState.Transform, new Transform3D(new Basis(turn.G), transform.position.G));
    }

    // One of the game's own: its weight and whether it is held are the game's to say.
    internal void Mirror(RigidBody3D node)
    {
        weight = node.Mass;
        still = node.Freeze;
        if (PS.BodyGetDirectState(host.rid) is { } state) balance = Vector3.From(state.CenterOfMassLocal);
    }

    internal void Placed() { if (host is { theirs: false } && gameObject.activeInHierarchy) PS.BodySetState(host.rid, PS.BodyState.Transform, new Transform3D(new Basis(transform.rotation.G), transform.position.G)); }

    // It came into the space: what it was told while it was out of it counts from now on.
    internal void Given()
    {
        Placed();
        PS.BodySetState(host.rid, PS.BodyState.LinearVelocity, velocity.G);
        PS.BodySetState(host.rid, PS.BodyState.AngularVelocity, spin.G);
        if (asleep) PS.BodySetState(host.rid, PS.BodyState.Sleeping, true);
    }
}
