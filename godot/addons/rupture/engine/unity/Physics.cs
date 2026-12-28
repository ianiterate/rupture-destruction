using System.Collections.Generic;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public static class Physics
{
    internal static Rid space;
    internal static PhysicsDirectSpaceState3D Direct;

    /// <summary>All there is from now on is in a space.</summary>
    /// <param name="its">The space.</param>
    /// <param name="direct">What says what is where in it.</param>
    internal static void Enter(Rid its, PhysicsDirectSpaceState3D direct) => (space, Direct) = (its, direct);

    public static Vector3 gravity => new(0f, -9.81f, 0f);
    public static PhysicsScene defaultPhysicsScene => default;
    public static void IgnoreLayerCollision(int a, int b, bool ignore) => Layers.Ignore(a, b, ignore);
    public static void SyncTransforms() => Host.Settle();
    /// <summary>Makes what a mesh collides as before it is needed. (Only of a convex one: the others are of one collider each.)</summary>
    public static void BakeMesh(EntityId id, bool convex, MeshColliderCookingOptions o = default) { if (convex && id.Of is Mesh mesh) Hulls.Ahead(mesh); }

    static readonly Dictionary<(ulong, ulong), int> apart = new();
    /// <summary>Godot keeps two bodies apart, not two of their shapes: counted, so the last one that asks ends it.</summary>
    public static void IgnoreCollision(Collider a, Collider b, bool ignore = true)
    {
        if (a.host is null || b.host is null) return;
        var key = (a.host.rid.Id, b.host.rid.Id);
        apart.TryGetValue(key, out int n);
        n += ignore ? 1 : -1;
        if (n == 0) apart.Remove(key); else apart[key] = n;
        if (ignore && n == 1) { PS.BodyAddCollisionException(a.host.rid, b.host.rid); PS.BodyAddCollisionException(b.host.rid, a.host.rid); }
        if (!ignore && n == 0) { PS.BodyRemoveCollisionException(a.host.rid, b.host.rid); PS.BodyRemoveCollisionException(b.host.rid, a.host.rid); }
    }

    /// <summary>A body of the game's own scene never touches one of ours.</summary>
    internal static void KeepApart(Collider ours, CollisionObject3D theirs)
    {
        PS.BodyAddCollisionException(ours.host.rid, theirs.GetRid());
        PS.BodyAddCollisionException(theirs.GetRid(), ours.host.rid);
    }

    /// <summary>How far two colliders are into each other. (A hull counts as the box round it.)</summary>
    public static bool ComputePenetration(Collider a, Vector3 pa, Quaternion qa, Collider b, Vector3 pb, Quaternion qb, out Vector3 way, out float depth)
        => TurnedBox.Of(a, pa, qa).Into(TurnedBox.Of(b, pb, qb), out way, out depth);
}
