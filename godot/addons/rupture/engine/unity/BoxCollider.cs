using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public sealed class BoxCollider : Collider
{
    const float Thinnest = 0.01f;       // half of a side, m
    readonly Rid box = PS.BoxShapeCreate();
    Vector3 middle, half = Vector3.one;
    bool sized;     // the engine knows how large it is
    internal override Rid Shape
    {
        get
        {
            if (!sized) PS.ShapeSetData(box, new Godot.Vector3(Mathf.Max(Thinnest, half.x * 0.5f), Mathf.Max(Thinnest, half.y * 0.5f), Mathf.Max(Thinnest, half.z * 0.5f)));
            sized = true;
            return box;
        }
    }
    internal override Vector3 Middle => middle;
    internal override Bounds Own => new(middle, half);
    public Vector3 center { get => middle; set { if (middle.Equals(value)) return; middle = value; Changed(); } }
    public Vector3 size
    {
        get => half;
        set { if (half.Equals(value)) return; half = value; sized = false; Changed(); }
    }
    internal override void CopyTo(GameObject made)
    {
        var copy = made.AddComponent<BoxCollider>();
        copy.center = middle;
        copy.size = half;
        CopyOnto(copy);
    }
    internal override void OnGone() { if (isGone) return; base.OnGone(); Host.Later(box); }
}
