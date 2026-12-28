using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public sealed class SphereCollider : Collider
{
    readonly Rid ball = PS.SphereShapeCreate();
    float reach = 0.5f;
    internal override Rid Shape => ball;
    internal override Bounds Own => new(Vector3.zero, Vector3.one * (reach * 2f));
    public float radius { get => reach; set { reach = value; PS.ShapeSetData(ball, value); Changed(); } }
    internal override void OnMade() { PS.ShapeSetData(ball, reach); base.OnMade(); }
    internal override void OnGone() { if (isGone) return; base.OnGone(); Host.Later(ball); }
}
