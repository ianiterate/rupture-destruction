#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using UnityEngine;
using PS = Godot.PhysicsServer3D;

namespace Rupture.EditorSide;

/// <summary>
/// What stands still in the open scene, in a world of its own that nothing else is in: what melts in a preview rests on it, runs down
/// on it and pools there. The scene's own bodies are not touched.
/// </summary>
sealed class HeatSolids : IDisposable
{
    readonly Rid space = PS.SpaceCreate();
    readonly List<GameObject> made = new();

    /// <summary>Initializes a new instance of the <see cref="HeatSolids"/> class: nothing is in it yet.</summary>
    internal HeatSolids()
    {
        Physics.Enter(space, PS.SpaceGetDirectState(space));
    }

    /// <summary>Takes in one thing of the scene, if it stands still.</summary>
    internal void Add(Node one)
    {
        switch (one)
        {
            case RigidBody3D or CharacterBody3D or AnimatableBody3D: break;
            case PhysicsBody3D body: AddBody(body); break;
            case CsgShape3D { UseCollision: true } solid when solid.IsRootShape():
                if (solid.BakeCollisionShape() is { } shape) AddShape(Stand(solid), shape, Transform3D.Identity);
                break;
        }
    }

    void AddBody(PhysicsBody3D body)
    {
        GameObject stands = null;
        foreach (uint owner in Array.ConvertAll(body.GetShapeOwners(), id => (uint)id))
        {
            if (body.IsShapeOwnerDisabled(owner)) continue;
            for (int i = 0; i < body.ShapeOwnerGetShapeCount(owner); i++) AddShape(stands ??= Stand(body), body.ShapeOwnerGetShape(owner, i), body.ShapeOwnerGetTransform(owner));
        }
    }

    // (Its box is only asked for whether something lies under a point.)
    static void AddShape(GameObject to, Shape3D shape, Transform3D place)
    {
        var host = to.GetComponent<TheirCollider>()?.host ?? new Host(to.transform, null);
        var one = to.AddComponent<TheirCollider>();
        var box = place * shape.GetDebugMesh().GetAabb();
        one.host = host;
        one.box = new Bounds(UnityEngine.Vector3.From(box.GetCenter()), UnityEngine.Vector3.From(box.Size));
        one.changed = false;
        host.shapes.Add(one);
        PS.BodyAddShape(host.rid, shape.GetRid(), place);
        host.Stale();
    }

    GameObject Stand(Node3D one)
    {
        var stands = new GameObject(one.Name);
        stands.transform.SetPositionAndRotation(UnityEngine.Vector3.From(one.GlobalPosition), UnityEngine.Quaternion.From(one.GlobalBasis.GetRotationQuaternion()));
        made.Add(stands);
        return stands;
    }

    /// <summary>Takes in a mesh of the scene as it stands there: a part of a building, or an object.</summary>
    internal void AddMesh(MeshInstance3D mesh)
    {
        var stands = Stand(mesh);
        stands.transform.localScale = UnityEngine.Vector3.From(mesh.GlobalBasis.Scale);
        Solid(stands, UnityEngine.MeshReader.Read(mesh.Mesh, mesh.Name));
    }

    /// <summary>Makes something solid that was made already.</summary>
    internal static void Solid(GameObject one, UnityEngine.Mesh mesh)
    {
        var solid = one.AddComponent<MeshCollider>();
        solid.convex = false;
        solid.sharedMesh = mesh;
    }

    /// <summary>All of it goes.</summary>
    public void Dispose()
    {
        foreach (var one in made) UnityEngine.Object.DestroyImmediate(one);
        Physics.SyncTransforms();
        Physics.Enter(default, null);
        PS.FreeRid(space);
    }
}
#endif
