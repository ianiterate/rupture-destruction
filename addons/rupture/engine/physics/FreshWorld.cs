using System;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>
/// Moves all there is to see and to touch into a new world, as if the level had just been loaded. A physics engine works through its bodies
/// in the order in which they came and went, and that alone lets the same collapse go another way.
/// </summary>
static class FreshWorld
{
    const float Everywhere = 20000f;        // m
    const int Most = 512;                   // bodies found at a time
    static readonly PS.AreaParameter[] pulls = { PS.AreaParameter.Gravity, PS.AreaParameter.GravityVector, PS.AreaParameter.LinearDamp, PS.AreaParameter.AngularDamp };

    /// <summary>Makes one for the viewport a node is seen in, and moves the game's own nodes into it.</summary>
    /// <returns>The new world, and the one before it.</returns>
    internal static (World3D Now, World3D Before) For(Node level)
    {
        var owner = OwnerOf(level.GetViewport());
        var before = owner.FindWorld3D();
        var now = new World3D { Environment = before.Environment, FallbackEnvironment = before.FallbackEnvironment, CameraAttributes = before.CameraAttributes };
        owner.World3D = now;
        now = owner.FindWorld3D();          // (a viewport with a world of its own takes a copy)
        foreach (var what in pulls) PS.AreaSetParam(now.Space, what, PS.AreaGetParam(before.Space, what));
        Lead(level.GetTree().Root, before, now);
        return (now, before);
    }

    // (One without a world of its own shows that of the viewport it is in.)
    static Viewport OwnerOf(Viewport seen)
    {
        while (!seen.OwnWorld3D && seen.World3D == null && seen.GetParent()?.GetViewport() is { } outer) seen = outer;
        return seen;
    }

    /// <summary>What is still in the old one belongs to no node that moves along: a floor of CSG shapes, a body made by code.</summary>
    internal static void Rest(World3D before, World3D now)
    {
        using var all = new Godot.BoxShape3D { Size = Godot.Vector3.One * Everywhere };
        using var ask = new PhysicsShapeQueryParameters3D { Shape = all };
        while (true)
        {
            var left = before.DirectSpaceState.IntersectShape(ask, Most);
            var bodies = new System.Collections.Generic.SortedDictionary<ulong, Rid>();
            foreach (var one in left) { var rid = one["rid"].AsRid(); bodies[rid.Id] = rid; }
            if (bodies.Count == 0) return;
            foreach (var body in bodies.Values) PS.BodySetSpace(body, now.Space);
        }
    }

    // What finds its way goes by the map of the world it is in, and does not look for another by itself.
    static void Lead(Node level, World3D before, World3D now)
    {
        Each<NavigationRegion3D>(level, one => { if (one.GetNavigationMap() == before.NavigationMap) one.SetNavigationMap(now.NavigationMap); });
        Each<NavigationLink3D>(level, one => { if (one.GetNavigationMap() == before.NavigationMap) one.SetNavigationMap(now.NavigationMap); });
        Each<NavigationAgent3D>(level, one => { if (one.GetNavigationMap() == before.NavigationMap) one.SetNavigationMap(now.NavigationMap); });
        Each<NavigationObstacle3D>(level, one => { if (one.GetNavigationMap() == before.NavigationMap) one.SetNavigationMap(now.NavigationMap); });
    }

    static void Each<T>(Node under, Action<T> what)
        where T : Node
    {
        foreach (var one in under.FindChildren("*", typeof(T).Name, true, false)) what((T)one);
    }
}
