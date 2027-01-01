using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public readonly struct PhysicsScene
{
    static readonly RaycastHit[] first = new RaycastHit[1];
    static Rid box, ball;

    // (One hit for each body, the nearest: Godot gives one at a time, and the rest are not needed here.)
    public int Raycast(Vector3 from, Vector3 way, RaycastHit[] into, float reach, int layers = ~0, QueryTriggerInteraction t = default)
    {
        Physics.SyncTransforms();
        using var ask = PhysicsRayQueryParameters3D.Create(from.G, (from + way * reach).G, (uint)layers);
        var skip = new Godot.Collections.Array<Rid>();
        using var under = new Still<Godot.Collections.Array>((Godot.Collections.Array)skip);
        int n = 0;
        while (n < into.Length)
        {
            using var held = new Still<Godot.Collections.Dictionary>(Physics.Direct.IntersectRay(ask));
            var hit = held.It;
            if (hit.Count == 0) break;
            var rid = hit[Touched.Body].AsRid();
            skip.Add(rid);
            ask.Exclude = skip;
            if (Adopted.Shape(rid, hit[Touched.Shape].AsInt32()) is not { } met) continue;
            var at = Vector3.From(hit[Touched.Point].AsVector3());
            into[n++] = new RaycastHit { collider = met, point = at, normal = Vector3.From(hit[Touched.Normal].AsVector3()), distance = (at - from).magnitude };
        }
        return n;
    }

    public bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float reach, int layers = ~0, QueryTriggerInteraction t = default)
    {
        bool met = Raycast(from, way, first, reach, layers, t) > 0;
        hit = met ? first[0] : default;
        return met;
    }

    internal static void FreeAll()
    {
        if (box.IsValid) PS.FreeRid(box);
        if (ball.IsValid) PS.FreeRid(ball);
        box = ball = default;
    }

    public int OverlapBox(Vector3 middle, Vector3 half, Collider[] into, Quaternion turned, int layers = ~0, QueryTriggerInteraction t = default)
    {
        if (!box.IsValid) box = PS.BoxShapeCreate();
        PS.ShapeSetData(box, half.G);
        return Overlap(box, new Transform3D(new Basis(turned.G), middle.G), into, layers);
    }

    static int Overlap(Rid shape, Transform3D at, Collider[] into, int layers)
    {
        Physics.SyncTransforms();
        using var ask = new PhysicsShapeQueryParameters3D { ShapeRid = shape, Transform = at, CollisionMask = (uint)layers };
        int n = 0;
        foreach (var met in Touched.By(ask, into.Length)) into[n++] = met;
        return n;
    }

    public int OverlapSphere(Vector3 middle, float radius, Collider[] into, int layers = ~0, QueryTriggerInteraction t = default)
    {
        if (!ball.IsValid) ball = PS.SphereShapeCreate();
        PS.ShapeSetData(ball, radius);
        return Overlap(ball, new Transform3D(Basis.Identity, middle.G), into, layers);
    }
}
