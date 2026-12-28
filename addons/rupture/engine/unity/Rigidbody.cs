using System;
using System.Collections.Generic;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public sealed partial class Rigidbody : Component
{
    const float UsualSpinLoss = 0.05f;  // a second, as Unity has it
    const int MostContacts = 256;       // told of in one step

    /// <summary>The body of the game's own that the next one made stands for.</summary>
    internal static RigidBody3D Adopting;
    internal Host host;
    Vector3 velocity, spin, balance;        // m/s, radians a second, and its centre of mass in its own space
    float weight = 1f;                      // kg
    bool still, asleep, meets = true;
    bool balanced;                          // its centre of mass was given, and is not the engine's to work out
    // What it touches now, and what it touched before.
    internal Dictionary<Collider, Collision> touching = new(), before = new();

    internal override void OnMade()
    {
        if (Adopting is { } theirs) { Adopting = null; host = new Host(transform, this, theirs, theirs.GetRid()); return; }
        host = new Host(transform, this);
        Bodies.Changed(gameObject);
        PS.BodySetParam(host.rid, PS.BodyParameter.LinearDampMode, (int)PS.BodyDampMode.Replace);
        PS.BodySetParam(host.rid, PS.BodyParameter.AngularDampMode, (int)PS.BodyDampMode.Replace);
        PS.BodySetParam(host.rid, PS.BodyParameter.LinearDamp, 0f);
        PS.BodySetParam(host.rid, PS.BodyParameter.AngularDamp, UsualSpinLoss);
        PS.BodySetMaxContactsReported(host.rid, MostContacts);
        PS.BodySetStateSyncCallback(host.rid, Callable.From<PhysicsDirectBodyState3D>(Heard));
        host.Stale();
    }
    internal override void OnShown() { host.Stale(); if (!gameObject.activeInHierarchy) { touching.Clear(); before.Clear(); } }
    internal override void OnGone()
    {
        if (isGone) return;
        base.OnGone();
        host.Free();
        // (Taken off something that stays, it leaves it standing where it is.)
        if (!gameObject.Going) Bodies.Changed(gameObject);
    }
    internal override void CopyTo(GameObject made)
    {
        var copy = made.AddComponent<Rigidbody>();
        copy.mass = weight;
        copy.isKinematic = still;
        copy.detectCollisions = meets;
        copy.maxDepenetrationVelocity = maxDepenetrationVelocity;
    }

    public float mass { get => weight; set { weight = value; PS.BodySetParam(host.rid, PS.BodyParameter.Mass, value); } }
    public Vector3 centerOfMass
    {
        get
        {
            // (Worked out by the engine from its shapes, unless it was given.)
            if (balanced || host.theirs || !gameObject.activeInHierarchy) return balance;
            Physics.SyncTransforms();
            if (PS.BodyGetDirectState(host.rid) is { } state) balance = Vector3.From(state.CenterOfMassLocal);
            return balance;
        }

        set
        {
            balance = value;
            balanced = true;
            PS.BodySetParam(host.rid, PS.BodyParameter.CenterOfMass, value.G);
        }
    }

    /// <summary>Whether anything meets it.</summary>
    public bool detectCollisions
    {
        get
        {
            return meets;
        }

        set
        {
            if (meets == value) return;
            meets = value;
            foreach (var part in host.shapes) part.changed = true;
            host.Stale();
        }
    }
    public Vector3 worldCenterOfMass => transform.TransformPoint(centerOfMass);
    public Vector3 linearVelocity { get => velocity; set { if (still) return; velocity = value; PS.BodySetState(host.rid, PS.BodyState.LinearVelocity, value.G); } }
    public Vector3 angularVelocity { get => spin; set { if (still) return; spin = value; PS.BodySetState(host.rid, PS.BodyState.AngularVelocity, value.G); } }
    public Vector3 position
    {
        get
        {
            return transform.position;
        }

        set
        {
            transform.position = value;
            // (One of the game's own is placed nowhere but here: a bullet, against what it struck.)
            if (host.theirs) PS.BodySetState(host.rid, PS.BodyState.Transform, new Transform3D(new Basis(transform.rotation.G), value.G));
        }
    }
    public Quaternion rotation { get => transform.rotation; set => transform.rotation = value; }
    public RigidbodyInterpolation interpolation { get; set; }
    public CollisionDetectionMode collisionDetectionMode { get; set; }
    public float maxDepenetrationVelocity { get; set; }
    public bool isKinematic
    {
        get
        {
            return still;
        }

        set
        {
            if (still == value) return;
            still = value;
            if (value) { velocity = spin = Vector3.zero; touching.Clear(); before.Clear(); }
            PS.BodySetMode(host.rid, value ? PS.BodyMode.Static : PS.BodyMode.Rigid);
        }
    }
    public bool IsSleeping() => asleep;
    public void Sleep() { velocity = spin = Vector3.zero; asleep = true; if (!still) PS.BodySetState(host.rid, PS.BodyState.Sleeping, true); }
    public void WakeUp() { asleep = false; if (!still) PS.BodySetState(host.rid, PS.BodyState.Sleeping, false); }
    // (The engine works the inertia out from the shapes by itself, as long as none is given.)
    public void ResetInertiaTensor() { }
    public Vector3 GetPointVelocity(Vector3 p) => velocity + Vector3.Cross(spin, p - worldCenterOfMass);
    public void AddForce(Vector3 f, ForceMode mode = ForceMode.Force)
    {
        if (mode == ForceMode.VelocityChange) linearVelocity += f;
        else AddForceAtPosition(mode == ForceMode.Acceleration ? f * weight : f, worldCenterOfMass, mode);
    }

    /// <summary>What it would meet on its way.</summary>
    public bool SweepTest(Vector3 way, out RaycastHit hit, float reach, QueryTriggerInteraction t = default)
    {
        Physics.SyncTransforms();
        hit = default;
        bool any = false;
        foreach (var part in host.shapes)
        {
            if (!part.Solid || !Sweep.First(part, way, any ? hit.distance : reach, out var one)) continue;
            hit = one;
            any = true;
        }

        return any;
    }
    public RaycastHit[] SweepTestAll(Vector3 way, float reach, QueryTriggerInteraction t = default)
    {
        Physics.SyncTransforms();
        var met = new Dictionary<Collider, RaycastHit>();
        foreach (var part in host.shapes) if (part.Solid) Sweep.Along(part, way, reach, met);
        var hits = new RaycastHit[met.Count];
        met.Values.CopyTo(hits, 0);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        return hits;
    }
    public void AddForceAtPosition(Vector3 f, Vector3 at, ForceMode mode = ForceMode.Force)
    {
        if (still) return;
        if (mode == ForceMode.Impulse) PS.BodyApplyImpulse(host.rid, f.G, (at - transform.position).G);
        else PS.BodyApplyForce(host.rid, f.G, (at - transform.position).G);
    }
    public Vector3 ClosestPointOnBounds(Vector3 p)
    {
        var best = transform.position; float near = float.MaxValue;
        foreach (var c in host.shapes)
        {
            if (!c.Solid) continue;
            var q = c.ClosestPointOnBounds(p); float d = (q - p).sqrMagnitude;
            if (d < near) { near = d; best = q; }
        }
        return best;
    }
}
