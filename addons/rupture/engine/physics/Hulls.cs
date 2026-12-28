using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>
/// What convex meshes collide as: one shape for each mesh. Working one out is most of what a piece costs the physics as it comes loose, so
/// it is done ahead of that, on another thread, wherever the game asks for it.
/// </summary>
static class Hulls
{
    const int AtOnce = 64;      // worked out in one go

    sealed class Hull
    {
        internal Rid shape;
        internal Vector3[] of;      // the points it was made of
        internal Task making;       // null: it is done, or nobody began
    }

    static readonly ConcurrentDictionary<Mesh, Hull> all = new();
    static readonly ConcurrentQueue<Hull> asked = new();
    static Rid apart;                                   // a space in which there is nothing
    static PhysicsDirectSpaceState3D nowhere;           // what says what is met there

    /// <summary>To be said once before any is asked for, by the game's own thread: no other may.</summary>
    internal static void Open()
    {
        if (nowhere != null) return;
        apart = PS.SpaceCreate();
        nowhere = PS.SpaceGetDirectState(apart);
    }

    /// <summary>Has the shape of a mesh worked out before it is needed. (Any thread may ask.)</summary>
    internal static void Ahead(Mesh mesh)
    {
        var points = mesh.vertices;
        if (points.Length == 0 || all.ContainsKey(mesh)) return;
        var hull = new Hull { shape = PS.ConvexPolygonShapeCreate(), of = points };
        Give(hull);
        all[mesh] = hull;
        asked.Enqueue(hull);
    }

    /// <summary>What was asked for is begun: once a frame, by the game's own thread.</summary>
    internal static void Begin()
    {
        if (asked.IsEmpty || nowhere == null) return;
        var wanted = new List<Hull>();
        while (asked.TryDequeue(out var hull)) if (hull.of != null) wanted.Add(hull);
        // (What another thread told the physics engine it only hears as the game's own next speaks to it.)
        PS.SpaceIsActive(apart);
        for (int i = 0; i < wanted.Count; i += AtOnce)
        {
            var some = wanted.GetRange(i, Math.Min(AtOnce, wanted.Count - i));
            var work = Task.Run(() => { foreach (var hull in some) WorkOut(hull); });
            foreach (var hull in some) hull.making = work;
        }
    }

    // The engine works a hull out when it is first met by something: so it is asked what that meets where there is nothing.
    static void WorkOut(Hull hull)
    {
        using var ask = new PhysicsShapeQueryParameters3D { ShapeRid = hull.shape };
        nowhere.IntersectShape(ask, 1);
    }

    /// <summary>The shape of a mesh as it is now.</summary>
    internal static Rid Of(Mesh mesh)
    {
        var points = mesh.vertices;
        if (!all.TryGetValue(mesh, out var hull)) all[mesh] = hull = new Hull { shape = PS.ConvexPolygonShapeCreate() };
        Await(hull);
        if (ReferenceEquals(hull.of, points)) return hull.shape;
        // (Its points have moved since: the same shape takes the new ones.)
        hull.of = points;
        Give(hull);
        return hull.shape;
    }

    static void Give(Hull hull) => PS.ShapeSetData(hull.shape, HullPoints.Of(hull.of));

    static void Await(Hull hull)
    {
        hull.making?.Wait();
        hull.making = null;
    }

    /// <summary>A mesh that is gone needs none.</summary>
    internal static void Forget(Mesh mesh)
    {
        if (!all.TryRemove(mesh, out var hull)) return;
        Await(hull);
        hull.of = null;
        Host.Later(hull.shape);
    }

    /// <summary>The game ends.</summary>
    internal static void FreeAll()
    {
        foreach (var hull in all.Values) { Await(hull); PS.FreeRid(hull.shape); }
        all.Clear();
        asked.Clear();
        nowhere = null;
        if (apart.IsValid) PS.FreeRid(apart);
        apart = default;
    }
}
