using System.Collections.Generic;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>What a body's colliders would meet on their way.</summary>
static class Sweep
{
    const int Most = 256;       // hits for one step of the way
    const float Touch = 0.005f; // m

    /// <summary>
    /// Adds what one collider meets first, for each thing it meets, with how far on that is. It is asked in steps no longer than
    /// the collider is thick, so that nothing is jumped over.
    /// </summary>
    internal static void Along(Collider one, Vector3 way, float reach, Dictionary<Collider, RaycastHit> met)
    {
        var host = one.host;
        int index = host.shapes.IndexOf(one);
        var box = one.bounds;
        float step = Mathf.Max(0.05f, Mathf.Min(box.size.x, box.size.y, box.size.z)), gone = 0f;
        var at = new Transform3D(new Basis(host.frame.rotation.G), host.frame.position.G) * PS.BodyGetShapeTransform(host.rid, index);
        using var ask = new PhysicsShapeQueryParameters3D { ShapeRid = PS.BodyGetShape(host.rid, index), Margin = 0.01f, Exclude = new() { host.rid } };
        do
        {
            gone = Mathf.Min(gone + step, reach);
            ask.Transform = at.Translated((way * gone).G);
            foreach (var hit in Physics.Direct.IntersectShape(ask, Most))
            {
                if (Adopted.Shape(hit["rid"].AsRid(), hit["shape"].AsInt32()) is not { } with) continue;
                if (!met.ContainsKey(with)) met[with] = new RaycastHit { collider = with, point = with.ClosestPoint(box.center), normal = -way, distance = Mathf.Max(0f, gone - step) };
            }
        }
        while (gone < reach);
    }

    /// <summary>What one collider meets first, to the millimetre: for what is small and fast, and put against what it meets.</summary>
    internal static bool First(Collider one, Vector3 way, float reach, out RaycastHit met)
    {
        met = default;
        var host = one.host;
        int index = host.shapes.IndexOf(one);
        var at = new Transform3D(new Basis(host.frame.rotation.G), host.frame.position.G) * PS.BodyGetShapeTransform(host.rid, index);
        using var ask = new PhysicsShapeQueryParameters3D { ShapeRid = PS.BodyGetShape(host.rid, index), Transform = at, Motion = (way * reach).G, Exclude = new() { host.rid } };
        var free = Physics.Direct.CastMotion(ask);
        if (free.Length < 2 || free[1] >= 1f) return false;
        // (Where it just touches, a little into it so that it is found.)
        ask.Motion = Godot.Vector3.Zero;
        ask.Transform = at.Translated((way * (free[1] * reach)).G);
        ask.Margin = Touch;
        using var there = Physics.Direct.GetRestInfo(ask);
        if (there.Count == 0 || Adopted.Shape(there["rid"].AsRid(), there["shape"].AsInt32()) is not { } with) return false;
        met = new RaycastHit { collider = with, point = Vector3.From(there["point"].AsVector3()), normal = Vector3.From(there["normal"].AsVector3()), distance = free[0] * reach };
        return true;
    }
}
