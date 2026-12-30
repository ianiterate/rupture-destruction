using System.Collections.Generic;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>One of the physics engine's bodies: a rigid body with the colliders under it, or what stands still on one object.</summary>
sealed class Host
{
    internal static readonly Dictionary<ulong, Host> all = new();
    static readonly List<Host> stale = new();
    static readonly List<Rid> unused = new();
    const int Few = 8;
    const float Friction = 0.6f;    // as Unity has it
    internal readonly Rid rid;
    /// <summary>Whether it is a body of the game's own scene, which only it may place, switch off or free.</summary>
    internal readonly bool theirs;
    internal readonly Rigidbody body;
    internal readonly Transform frame;
    internal readonly List<Collider> shapes = new();
    readonly CollisionObject3D node;    // the game's own body it stands for
    bool isStale, inSpace, isGround;
    static ulong moment;        // of those that come into the space together
    static int came;
    (ulong Moment, int Number) turn;
    bool waits;                 // it was made switched off

    /// <summary>Debris lands on it: it is no piece that can move or break any more.</summary>
    internal bool IsGround
    {
        get
        {
            return isGround;
        }

        set
        {
            if (isGround == value) return;
            isGround = value;
            PutOnLayers();
        }
    }

    internal Host(Transform frame, Rigidbody body, CollisionObject3D node, Rid given)
    {
        this.frame = frame; this.body = body; this.node = node; rid = given; theirs = true;
        turn = (rid.Id, 0);
        all[rid.Id] = this;
        PutOnLayers();
    }

    internal Host(Transform frame, Rigidbody body)
    {
        this.frame = frame; this.body = body;
        waits = !frame.gameObject.activeInHierarchy;
        rid = PS.BodyCreate();
        turn = (rid.Id, 0);
        all[rid.Id] = this;
        PutOnLayers();
        PS.BodySetParam(rid, PS.BodyParameter.Friction, Friction);
        // (A new one can move, does not bounce, and one that moves is told its place as it comes into the space: a break makes thousands, and every word costs.)
        if (body is not null) return;
        PS.BodySetMode(rid, PS.BodyMode.Static);
        PS.BodySetState(rid, PS.BodyState.Transform, Pose(frame));
    }

    /// <summary>A collider goes to another body. What stands still is only there for its colliders, and goes with the last of them.</summary>
    internal void Drop(Collider one)
    {
        int i = shapes.IndexOf(one);
        if (i < 0) return;
        shapes.RemoveAt(i);
        if (!all.ContainsKey(rid.Id)) return;
        PS.BodyRemoveShape(rid, i);
        if (body is null && shapes.Count == 0) Free();
    }

    /// <summary>Its layers, and what it meets, as its object's layer says.</summary>
    internal void PutOnLayers()
    {
        if (node != null)
        {
            node.CollisionMask = Layers.Meets(node);
            frame.gameObject.layer = Layers.First(node.CollisionLayer);
            return;
        }

        if (theirs) return;
        int layer = frame.gameObject.layer;
        PS.BodySetCollisionLayer(rid, Layers.Bits(layer) | (isGround ? 1u << Layers.Ground : 0u));
        PS.BodySetCollisionMask(rid, Layers.Meets(layer));
    }

    static Transform3D Pose(Transform t) => new(new Basis(t.rotation.G), t.position.G);

    /// <summary>Something of it is to be told to the engine. (Not of what is switched off: it is told all when it is switched on, and stands in line from then on.)</summary>
    internal void Stale()
    {
        if (isStale || theirs || (!inSpace && !frame.gameObject.activeInHierarchy && !frame.gameObject.Going)) return;
        isStale = true;
        stale.Add(this);
    }

    /// <summary>
    /// Which of two comes first wherever the order counts: the one that was made first. What was made switched off goes by when it came into the
    /// space: it may have been made long before, a few in each frame, and how many is another number on another computer.
    /// </summary>
    internal static int InTurn(Host a, Host b) => a.turn.CompareTo(b.turn);

    // (The engine numbers all it makes in one row. A shape made now has its place in it.)
    void TakeTurn()
    {
        if (!waits) return;
        waits = false;
        if (moment == 0)
        {
            var now = PS.SphereShapeCreate();
            moment = now.Id >> 32 << 32;
            PS.FreeRid(now);
        }

        turn = (moment, ++came);
    }

    internal static void Settle()
    {
        // (By index: settling one can make no other stale, but a game's own call may.)
        for (int i = 0; i < stale.Count; i++) stale[i].Renew();
        stale.Clear();
        moment = 0;
        came = 0;
        FreeUnused();
    }

    static void FreeUnused()
    {
        foreach (var shape in unused) PS.FreeRid(shape);
        unused.Clear();
    }

    /// <summary>The game ends: all that is left of ours goes.</summary>
    internal static void FreeAll()
    {
        foreach (var host in new List<Host>(all.Values)) host.Free();
        stale.Clear();
        FreeUnused();
        MeshCollider.FreeAll();
    }

    /// <summary>A shape that goes once the body it was of has let go of it.</summary>
    internal static void Later(Rid shape) => unused.Add(shape);

    /// <summary>All of ours goes into another space, in the order in which it was made. It touches nothing there yet.</summary>
    internal static void MoveTo(Rid space)
    {
        var ours = new List<Host>();
        foreach (var host in all.Values)
        {
            host.body?.touching.Clear();
            host.body?.before.Clear();
            if (host.inSpace) ours.Add(host);
        }

        ours.Sort((a, b) => a.frame.gameObject.Born.CompareTo(b.frame.gameObject.Born));
        foreach (var host in ours)
        {
            PS.BodySetSpace(host.rid, space);
            host.body?.Given();
        }
    }

    void Renew()
    {
        isStale = false;
        if (!all.ContainsKey(rid.Id)) return;
        if (!frame) { Free(); return; }
        if (body is null) PS.BodySetState(rid, PS.BodyState.Transform, Pose(frame));
        bool aside = inSpace && body is null && ManyChanged();
        if (aside) PS.BodySetSpace(rid, default);
        for (int i = 0; i < shapes.Count; i++) if (shapes[i].changed) shapes[i].Put(this, i);
        if (aside) PS.BodySetSpace(rid, Physics.space);
        bool wanted = frame.gameObject.activeInHierarchy;
        if (wanted != inSpace) { inSpace = wanted; if (wanted) { TakeTurn(); body?.HearOf(0); } PS.BodySetSpace(rid, wanted ? Physics.space : default); if (wanted) body?.Given(); }
    }

    // The engine goes through all the shapes of a body in its space for every one of them that changes. A storey cut in small cubes has
    // hundreds, and changing them all took it a quarter of a second: what stands still is set aside for as long as that takes.
    bool ManyChanged()
    {
        int changed = 0;
        foreach (var shape in shapes) if (shape.changed && ++changed > Few) return true;
        return false;
    }

    internal void Free() { if (all.Remove(rid.Id) && !theirs) PS.FreeRid(rid); }
}
