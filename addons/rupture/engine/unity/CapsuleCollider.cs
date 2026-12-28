using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public sealed class CapsuleCollider : Collider
{
    readonly Rid capsule = PS.CapsuleShapeCreate();
    float reach = 0.5f, tall = 2f;
    internal override Rid Shape => capsule;
    internal override Bounds Own => new(Vector3.zero, new Vector3(reach * 2f, tall, reach * 2f));
    public float radius { get => reach; set { reach = value; Give(); Changed(); } }
    public float height { get => tall; set { tall = value; Give(); Changed(); } }
    void Give() => PS.ShapeSetData(capsule, new Godot.Collections.Dictionary { ["radius"] = reach, ["height"] = tall });
    internal override void OnMade() { Give(); base.OnMade(); }
    internal override void OnGone() { if (isGone) return; base.OnGone(); Host.Later(capsule); }
}
