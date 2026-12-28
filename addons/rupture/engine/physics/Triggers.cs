using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>
/// The colliders that stop nothing and only feel what goes through them: a blade. After each physics step they are looked at where they
/// are then, and their scripts are told what came in, what is still in and what is out again.
/// </summary>
static class Triggers
{
    const int Most = 256;       // in one of them at once

    sealed class One
    {
        internal Collider collider;
        internal HashSet<Collider> within = new(), before = new();
    }

    static readonly List<One> all = new();
    static readonly List<Collider> told = new();

    internal static void Add(Collider one) => all.Add(new One { collider = one });

    internal static void Remove(Collider one) => all.RemoveAll(t => ReferenceEquals(t.collider, one));

    internal static void Tell()
    {
        if (all.Count == 0) return;
        Physics.SyncTransforms();
        foreach (var one in all.ToArray()) if (one.collider) Look(one);
    }

    static void Look(One one)
    {
        (one.before, one.within) = (one.within, one.before);
        one.within.Clear();
        if (one.collider.IsOn) Find(one);
        Say(one, one.within, c => one.before.Contains(c) ? c1 => c1.isIn : c1 => c1.goesIn);
        one.before.ExceptWith(one.within);
        Say(one, one.before, _ => c1 => c1.comesOut);
    }

    static void Find(One one)
    {
        var t = one.collider.transform;
        var place = (t.localToWorldMatrix * Matrix4x4.Translate(one.collider.Middle)).G;
        using var ask = new PhysicsShapeQueryParameters3D { ShapeRid = one.collider.Shape, Transform = place };
        foreach (var hit in Physics.Direct.IntersectShape(ask, Most))
        {
            if (Adopted.Shape(hit["rid"].AsRid(), hit["shape"].AsInt32()) is not { } with) continue;
            // (Not what it is part of itself: the machine that carries it.)
            if (with.Solid && !with.transform.IsChildOf(t.root)) one.within.Add(with);
        }
    }

    // In the same order each time: the engine tells of them in any.
    static void Say(One one, HashSet<Collider> of, System.Func<Collider, System.Func<ScriptCalls, System.Action<MonoBehaviour, Collider>>> what)
    {
        told.Clear();
        told.AddRange(of);
        told.Sort(Contacts.InOrder);
        foreach (var other in told.ToArray())
        {
            if (!other) continue;
            var which = what(other);
            foreach (var part in one.collider.gameObject.parts.ToArray())
                if (part is MonoBehaviour script && script && script.isActiveAndEnabled) which(script.calls)?.Invoke(script, other);
        }
    }
}
