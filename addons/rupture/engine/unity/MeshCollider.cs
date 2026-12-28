using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

public sealed class MeshCollider : Collider
{
    static Rid none;
    Rid ground;         // (a mesh that is not convex is the shape of this one alone, and goes with it)
    Mesh mesh;
    bool hull;
    public bool convex { get => hull; set { if (hull == value) return; hull = value; if (mesh) sharedMesh = mesh; } }
    public MeshColliderCookingOptions cookingOptions;
    public Mesh sharedMesh
    {
        get
        {
            return mesh;
        }

        set
        {
            mesh = value;
            ForgetGround();
            Changed();
            if (!host.theirs && host.body is null) host.IsGround = !convex;
        }
    }
    // (As in Unity it takes the mesh its object is drawn with, until it is given one.)
    internal override void OnMade()
    {
        if (gameObject.TryGetComponent<MeshFilter>(out var drawn)) mesh = drawn.sharedMesh;
        base.OnMade();
    }

    internal override Bounds Own => mesh ? mesh.bounds : default;
    internal override Rid Shape
    {
        get
        {
            if (!mesh) return Nothing();
            if (convex) return Hulls.Of(mesh);
            if (!ground.IsValid) ground = GroundOf(mesh);
            return ground;
        }
    }

    // What one without a mesh has for a shape.
    static Rid Nothing()
    {
        if (!none.IsValid) none = PS.BoxShapeCreate();
        return none;
    }

    // Its triangles as they are, for what never moves.
    static Rid GroundOf(Mesh m)
    {
        var points = m.vertices;
        var corners = m.triangles;
        var faces = new Godot.Vector3[corners.Length];
        for (int i = 0; i < corners.Length; i += 3) { faces[i] = points[corners[i]].G; faces[i + 1] = points[corners[i + 2]].G; faces[i + 2] = points[corners[i + 1]].G; }
        var r = PS.ConcavePolygonShapeCreate();
        PS.ShapeSetData(r, new Godot.Collections.Dictionary { ["faces"] = faces, ["backface_collision"] = true });
        return r;
    }

    internal override void OnGone()
    {
        if (isGone) return;
        base.OnGone();
        ForgetGround();
    }

    void ForgetGround()
    {
        if (ground.IsValid) Host.Later(ground);
        ground = default;
    }

    internal override void CopyTo(GameObject made)
    {
        var copy = made.AddComponent<MeshCollider>();
        copy.cookingOptions = cookingOptions;
        copy.convex = hull;
        if (mesh) copy.sharedMesh = mesh;
        CopyOnto(copy);
    }

    internal static void FreeAll()
    {
        Hulls.FreeAll();
        if (none.IsValid) PS.FreeRid(none);
        none = default;
    }
}
