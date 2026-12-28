using System.Collections.Generic;

namespace UnityEngine;

public class Transform : Component
{
    internal readonly List<Transform> children = new();
    Vector3 at, size = Vector3.one;
    Quaternion turn = Quaternion.identity;
    internal int version;
    public Transform parent { get; private set; }
    public int childCount => children.Count;
    public int GetSiblingIndex() => parent is null ? 0 : parent.children.IndexOf(this);
    public bool IsChildOf(Transform t) { for (var c = this; c is not null; c = c.parent) if (ReferenceEquals(c, t)) return true; return false; }
    public Transform GetChild(int i) => children[i];
    public Transform root { get { var t = this; while (t.parent is not null) t = t.parent; return t; } }

    void Moved() { version++; Collider.Moved(gameObject); foreach (var c in children) c.Moved(); }

    /// <summary>A number that is another as soon as it stands elsewhere in the world, whether it moved itself or what it hangs under did.</summary>
    internal int Moves { get { int n = version; for (var above = parent; above is not null; above = above.parent) n += above.version; return n; } }

    /// <summary>The physics moved it to another place: nothing has to be told.</summary>
    /// <param name="p">Where it is now.</param>
    /// <param name="q">How it is turned.</param>
    /// <param name="local">Whether that is seen from what it hangs under, and not in the world.</param>
    internal void Follow(Vector3 p, Quaternion q, bool local = false)
    {
        if (parent is not null && !local) { q = Quaternion.Inverse(parent.rotation) * q; p = parent.InverseTransformPoint(p); }
        at = p; turn = q; version++;
    }

    /// <summary>Lays it where one of Godot's is under what it hangs under, without telling anyone: once all are laid, what they hang under is Told.</summary>
    internal void Lay(Godot.Transform3D place)
    {
        at = Vector3.From(place.Origin);
        turn = Quaternion.From(place.Basis.Orthonormalized().GetRotationQuaternion());
        size = Vector3.From(place.Basis.Scale);
    }

    /// <summary>It, or what is under it, was laid elsewhere.</summary>
    internal void Told() => Moved();

    // Whether what is under it has another size in the world than its own.
    static bool Scales(Transform t) { for (; t is not null; t = t.parent) if (t.size != Vector3.one) return true; return false; }

    public void SetParent(Transform to, bool stays = true)
    {
        if (ReferenceEquals(to, parent)) return;
        Vector3 p = position; Quaternion q = rotation;
        if (stays && (Scales(parent) || Scales(to)))
        {
            Vector3 real = lossyScale, above = to is null ? Vector3.one : to.lossyScale;
            size = new Vector3(real.x / above.x, real.y / above.y, real.z / above.z);
        }

        int moved = Moves;
        parent?.children.Remove(this);
        parent = to;
        to?.children.Add(this);
        version += moved - Moves;       // (so that the number goes on from where it was)
        if (stays) { position = p; rotation = q; }
        Moved();
        Bodies.Reparented(gameObject);
    }
    public Vector3 localPosition { get => at; set { at = value; Moved(); } }
    public Quaternion localRotation { get => turn; set { turn = value; Moved(); } }
    public Vector3 localScale { get => size; set { size = value; Moved(); } }
    public Vector3 lossyScale => parent is null ? size : localToWorldMatrix.lossyScale;
    public void SetLocalPositionAndRotation(Vector3 p, Quaternion q) { at = p; turn = q; Moved(); }
    public void SetPositionAndRotation(Vector3 p, Quaternion q)
    {
        Follow(p, q);
        Moved();
    }
    public void GetLocalPositionAndRotation(out Vector3 p, out Quaternion q) { p = at; q = turn; }
    public void GetPositionAndRotation(out Vector3 p, out Quaternion q) { p = position; q = rotation; }
    public Vector3 position { get => parent is null ? at : parent.TransformPoint(at); set { at = parent is null ? value : parent.InverseTransformPoint(value); Moved(); } }
    public Quaternion rotation { get => parent is null ? turn : parent.rotation * turn; set { turn = parent is null ? value : Quaternion.Inverse(parent.rotation) * value; Moved(); } }
    public Matrix4x4 localToWorldMatrix => parent is null ? Matrix4x4.TRS(at, turn, size) : parent.localToWorldMatrix * Matrix4x4.TRS(at, turn, size);
    public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
    public Vector3 TransformPoint(Vector3 p) { p = turn * Vector3.Scale(p, size) + at; return parent is null ? p : parent.TransformPoint(p); }
    public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
    public Vector3 InverseTransformPoint(Vector3 p)
    {
        if (parent is not null) p = parent.InverseTransformPoint(p);
        p = Quaternion.Inverse(turn) * (p - at);
        return new Vector3(p.x / size.x, p.y / size.y, p.z / size.z);
    }
    public Vector3 TransformDirection(Vector3 v) => rotation * v;
    public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v;
    public Vector3 TransformVector(Vector3 v) => localToWorldMatrix.MultiplyVector(v);
    public Vector3 up => rotation * Vector3.up;
    public Vector3 right => rotation * Vector3.right;
    public Vector3 forward => rotation * Vector3.forward;
}
