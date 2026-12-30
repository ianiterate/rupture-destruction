using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public class Collider : Component
{
    internal Host host;
    internal bool changed = true;
    bool on = true, feels;
    // What the engine was last told of it.
    bool stops;
    Rid given;
    bool isNew;             // it was added, in the middle of the body, and nothing was told of it since
    /// <summary>It stops nothing: what is in it is only told of (see Triggers).</summary>
    public bool isTrigger
    {
        get
        {
            return feels;
        }

        set
        {
            if (feels == value) return;
            feels = value;
            if (value) Triggers.Add(this); else Triggers.Remove(this);
            Changed();
        }
    }
    public bool enabled { get => on; set { if (on == value) return; on = value; Changed(); } }
    /// <summary>How it grips. (In Godot that goes by the body, not by the shape: it is only remembered.)</summary>
    public PhysicsMaterial sharedMaterial { get; set; }
    public Rigidbody attachedRigidbody => host?.body;
    internal bool Solid => !feels && IsOn;
    internal bool IsOn => !isGone && on && gameObject.activeInHierarchy;

    internal override void OnMade() => Changed();
    internal override void OnShown() => Changed();
    internal override void OnGone() { on = false; Changed(); if (feels) Triggers.Remove(this); base.OnGone(); }
    /// <summary>What every kind of collider hands on to a copy of it.</summary>
    protected void CopyOnto(Collider copy) { copy.isTrigger = isTrigger; copy.enabled = on; }

    internal static void Moved(GameObject g) { foreach (var c in g.parts) if (c is Collider k) k.Changed(); else if (c is Rigidbody r) r.Placed(); }

    internal void Changed()
    {
        changed = true;
        if (host is null) Find();
        host.Stale();
    }

    /// <summary>It belongs to another body from here on, or to none that moves: a body was made above it, or went, or it was moved under one.</summary>
    internal void Rehost()
    {
        if (host is null || host.theirs) return;
        host.Drop(this);
        host = null;
        Changed();
    }

    // Which body it belongs to.
    void Find()
    {
        var rb = gameObject.Carrier;
        if (rb is not null) host = rb.host;
        else foreach (var c in gameObject.parts) if (c is Collider { host: { body: null, theirs: false } still }) { host = still; break; }
        host ??= new Host(transform, null);
        host.shapes.Add(this);
        given = Shape;
        isNew = true;
        stops = false;
        PS.BodyAddShape(host.rid, given, Transform3D.Identity, true);
    }

    internal virtual Rid Shape => default;
    internal virtual Vector3 Middle => Vector3.zero;

    internal void Put(Host h, int i)
    {
        changed = false;
        bool solid = Solid && h.body is not { detectCollisions: false };
        if (stops != solid) PS.BodySetShapeDisabled(h.rid, i, !solid);
        stops = solid;
        if (!solid) return;
        var shape = Shape;
        if (given != shape) PS.BodySetShape(h.rid, i, shape);
        given = shape;
        var own = ReferenceEquals(transform, h.frame) ? Matrix4x4.Scale(transform.lossyScale) : h.frame.worldToLocalMatrix * transform.localToWorldMatrix;
        var place = (own * Matrix4x4.Translate(Middle)).G;
        // (Told each time but the first: a body also wakes from it, and works out anew how it is balanced. A break makes thousands that lie in the middle.)
        if (!isNew || place != Transform3D.Identity) PS.BodySetShapeTransform(h.rid, i, place);
        isNew = false;
    }

    /// <summary>The box it fills in its own space.</summary>
    internal virtual Bounds Own => default;
    public Bounds bounds { get { var m = transform.localToWorldMatrix; return Rupture.Geometry.Across(Own, m); } }
    /// <summary>Where a ray meets it. (A hull counts as the box round it.)</summary>
    public bool Raycast(Ray ray, out RaycastHit hit, float reach)
    {
        hit = default;
        var a = transform.InverseTransformPoint(ray.origin);
        var b = transform.InverseTransformPoint(ray.origin + ray.direction);
        float scale = (b - a).magnitude;
        if (!Solid || !Own.IntersectRay(new Ray(a, b - a), out float d) || d < 0f || d / scale > reach) return false;
        hit = new RaycastHit { collider = this, distance = d / scale, point = ray.GetPoint(d / scale), normal = -ray.direction };
        return true;
    }
    public Vector3 ClosestPointOnBounds(Vector3 p) => bounds.ClosestPoint(p);
    public Vector3 ClosestPoint(Vector3 p) => transform.TransformPoint(Own.ClosestPoint(transform.InverseTransformPoint(p)));
}
