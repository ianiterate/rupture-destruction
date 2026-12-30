using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;

namespace UnityEngine;

/// <summary>
/// Who touches whom, told to the scripts as they expect it: once when it begins, every step while it lasts, once when it ends.
/// </summary>
static class Contacts
{
    static readonly List<Rigidbody> heard = new();
    static readonly Stack<Collision> spare = new();
    static readonly List<Collision> now = new(), ended = new();

    // (Heaps of rubble have tens of thousands of contacts, and asking the engine for one is what costs: where they are and how fast is
    // only asked of those that somebody is told of.)
    // (Compiled for speed at its first use: a break has thousands of bodies touch in the frames after it.)
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal static void Read(Rigidbody body, PhysicsDirectBodyState3D state, Vector3 change)
    {
        (body.before, body.touching) = (body.touching, body.before);
        foreach (var c in body.touching.Values) { c.at.Clear(); spare.Push(c); }
        body.touching.Clear();
        if (body.host.shapes.Count == 0) return;
        bool tellsAll = Listens(body.gameObject, Touch.Lasts), tells = tellsAll || Hears(body.gameObject);
        Collision last = null;
        int n = state.GetContactCount();
        body.HearOf(n);
        for (int i = 0; i < n; i++)
        {
            if (Adopted.Find(state.GetContactCollider(i), state.GetContactColliderId(i)) is not { } other) continue;
            int shape = other.shapes.Count == 1 ? 0 : state.GetContactColliderShape(i);
            if (shape < 0 || shape >= other.shapes.Count) continue;
            var with = other.shapes[shape];
            // (Several points of the same two come one after the other.)
            if (last is null || !ReferenceEquals(last.collider, with)) last = Of(body, with);
            if (!(last.begins ? tells || Hears(last.gameObject) : tellsAll)) continue;
            int own = body.host.shapes.Count > 1 ? state.GetContactLocalShape(i) : 0;
            last.at.Add(new ContactPoint
            {
                thisCollider = body.host.shapes[own < body.host.shapes.Count ? own : 0],
                point = Vector3.From(state.GetContactColliderPosition(i)),
                normal = Vector3.From(state.GetContactLocalNormal(i)),
                meets = Vector3.From(state.GetContactColliderVelocityAtPosition(i) - state.GetContactLocalVelocityAtPosition(i)),
            });
        }

        foreach (var c in body.touching.Values) if (c.at.Count > 0) Weigh(c, body, change);
        heard.Add(body);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    static Collision Of(Rigidbody body, Collider with)
    {
        if (body.touching.TryGetValue(with, out var c)) return c;
        c = spare.Count > 0 ? spare.Pop() : new Collision();
        c.collider = with;
        c.begins = !body.before.ContainsKey(with);
        body.touching[with] = c;
        return c;
    }

    // The engine only gives a guess of the impulse, and none for much of what a building lands on. So it is worked
    // out: the change of speed the step made to the body, as far as this contact can have made it.
    static void Weigh(Collision c, Rigidbody body, Vector3 change)
    {
        // (Several threads find the points, in any order.)
        c.at.Sort(ByPlace);
        c.relativeVelocity = c.at[0].meets;
        var way = c.at[0].normal;
        var rb = c.rigidbody;
        float moves = rb is null || rb.isKinematic ? body.mass : body.mass * rb.mass / (body.mass + rb.mass);
        c.impulse = way * Mathf.Min(Mathf.Max(0f, Vector3.Dot(change, way)) * body.mass, moves * c.relativeVelocity.magnitude);
    }

    /// <summary>Tells the scripts, after the physics step and before their next one.</summary>
    internal static void Tell()
    {
        // (The physics runs on several threads, and tells of them in any order: always in the same one here, so that the
        // same blow gives the same fall.)
        heard.Sort((a, b) => a.host.rid.Id.CompareTo(b.host.rid.Id));
        for (int i = 0; i < heard.Count; i++) if (heard[i]) Tell(heard[i]);
        heard.Clear();
    }

    static void Tell(Rigidbody body)
    {
        now.Clear();
        ended.Clear();
        foreach (var c in body.touching.Values) if (c.at.Count > 0) now.Add(c);
        if (Listens(body.gameObject, Touch.Ends)) foreach (var (with, c) in body.before) if (!body.touching.ContainsKey(with)) ended.Add(c);
        now.Sort(InOrder);
        ended.Sort(InOrder);
        foreach (var c in now)
        {
            Say(body.gameObject, c, c.begins ? Touch.Begins : Touch.Lasts);
            // (One that lies frozen hears nothing by itself, and neither does what has no body at all.)
            if (c.begins && c.rigidbody is null or { isKinematic: true }) Say(c.gameObject, FromTheOtherSide(c), Touch.Begins);
        }

        foreach (var c in ended) if (c.collider) Say(body.gameObject, c, Touch.Ends);
    }

    static Collision FromTheOtherSide(Collision c) => new()
    {
        collider = c.at[0].thisCollider,
        relativeVelocity = -c.relativeVelocity,
        impulse = -c.impulse,
        at = { new ContactPoint { point = c.at[0].point, normal = -c.at[0].normal, thisCollider = c.collider } },
    };

    static int ByPlace(ContactPoint a, ContactPoint b)
    {
        int by = a.point.x.CompareTo(b.point.x);
        if (by == 0) by = a.point.z.CompareTo(b.point.z);
        return by != 0 ? by : a.point.y.CompareTo(b.point.y);
    }

    static int InOrder(Collision a, Collision b) => InOrder(a.collider, b.collider);

    /// <summary>Always the same one first, whatever order the engine tells of them in.</summary>
    internal static int InOrder(Collider a, Collider b)
    {
        int by = a.host.rid.Id.CompareTo(b.host.rid.Id);
        return by != 0 ? by : a.host.shapes.IndexOf(a).CompareTo(b.host.shapes.IndexOf(b));
    }

    enum Touch { Begins, Lasts, Ends }

    static void Say(GameObject to, Collision c, Touch what)
    {
        var parts = to.parts;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] is not MonoBehaviour b || !b.isActiveAndEnabled) continue;
            (what == Touch.Begins ? b.calls.enter : what == Touch.Lasts ? b.calls.stay : b.calls.exit)?.Invoke(b, c);
        }
    }

    // Whether any script on an object has something to do when it touches something.
    static bool Hears(GameObject one)
    {
        foreach (var part in one.parts) if (part is MonoBehaviour { calls: { } calls } && (calls.enter ?? calls.stay ?? calls.exit) is not null) return true;
        return false;
    }

    // Whether any script on an object has something to do when that happens.
    static bool Listens(GameObject one, Touch to)
    {
        foreach (var part in one.parts) if (part is MonoBehaviour b && (to == Touch.Lasts ? b.calls.stay : b.calls.exit) is not null) return true;
        return false;
    }
}
