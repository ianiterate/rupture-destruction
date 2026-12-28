using System.Collections.Generic;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace UnityEngine;

/// <summary>Finds what stands for a body of the game's own, and makes it the first time.</summary>
static class Adopted
{
    static readonly List<(Rigidbody body, RigidBody3D node)> moving = new();
    static readonly List<(GameObject made, Node3D node)> led = new();      // moved by the game, not by the physics

    /// <summary>The body with a number, one of Rupture's or one of the game's; null if it is no body.</summary>
    internal static Host Find(Rid rid) => Host.all.TryGetValue(rid.Id, out var host) ? host : Find(rid, PS.BodyGetObjectInstanceId(rid));

    /// <summary>The body of a contact, which may be gone since: the node is told apart from it.</summary>
    /// <param name="rid">The body.</param>
    /// <param name="node">The number of its node, 0 if it has none.</param>
    /// <returns>It, or null if it is gone or not of this kind.</returns>
    internal static Host Find(Rid rid, ulong node)
    {
        if (Host.all.TryGetValue(rid.Id, out var host)) return host;
        return node != 0 && GodotObject.InstanceFromId(node) is Node3D of ? Take(of, rid) : null;
    }

    /// <summary>The node of the game's that a body belongs to. Null: it has none.</summary>
    internal static Node3D NodeOf(Rid rid) => GodotObject.InstanceFromId(PS.BodyGetObjectInstanceId(rid)) as Node3D;

    /// <summary>A body node of the game's scene as Rupture's code sees it.</summary>
    internal static GameObject Of(CollisionObject3D node) => Find(node.GetRid()).frame.gameObject;

    /// <summary>The collider that one of a body's shapes is, as a query tells of it. Null: there is none, or the game gave it that shape in this very step.</summary>
    internal static Collider Shape(Rid rid, int shape) => Find(rid) is { } host && shape >= 0 && shape < host.shapes.Count ? host.shapes[shape] : null;

    /// <summary>Whatever enters the scene is made to meet buildings. One that moves by itself is taken in at once: it may come to hit something.</summary>
    internal static void Entered(Node node)
    {
        if (node is RigidBody3D or CharacterBody3D) Find(((CollisionObject3D)node).GetRid());
    }

    static Host Take(Node3D node, Rid rid)
    {
        var made = new GameObject(node.Name) { Node = node };
        Place(made, node);
        var rigid = node as RigidBody3D;
        Host host;
        if (rigid != null)
        {
            Rigidbody.Adopting = rigid;
            var body = made.AddComponent<Rigidbody>();
            host = body.host;
            body.Mirror(rigid);
            PS.BodySetMaxContactsReported(rid, Mathf.Max(32, rigid.MaxContactsReported));
            moving.Add((body, rigid));
        }
        else
        {
            host = new Host(made.transform, null, node is CharacterBody3D walker ? walker : null, rid);
            if (node is not StaticBody3D || node is AnimatableBody3D) led.Add((made, node));
        }
        Shapes(made, host, node, rid);
        node.TreeExiting += Gone;
        return host;

        void Gone()
        {
            node.TreeExiting -= Gone;
            moving.RemoveAll(m => ReferenceEquals(m.node, node));
            led.RemoveAll(m => ReferenceEquals(m.node, node));
            host.Free();
            Object.Destroy(made);
        }
    }

    // The game gave it a shape, or took one away, since it was taken in: a vehicle that puts itself together as it enters the scene.
    static void Reshape(Rigidbody body, RigidBody3D node)
    {
        foreach (var one in body.host.shapes.ToArray()) Object.Destroy(one);
        body.host.shapes.Clear();
        Shapes(body.gameObject, body.host, node, body.host.rid);
    }

    // One collider for each shape, in the engine's order, with the box round it.
    static void Shapes(GameObject made, Host host, Node3D node, Rid rid)
    {
        int count = PS.BodyGetShapeCount(rid);
        var body = node as CollisionObject3D;
        for (int i = 0; i < count; i++)
        {
            TheirCollider one = node is CharacterBody3D ? made.AddComponent<CharacterController>() : made.AddComponent<TheirCollider>();
            one.host = host;
            host.shapes.Add(one);
            if (body == null) { one.box = new Bounds(Vector3.zero, Vector3.one * 1000f); continue; }
            uint owner = body.ShapeFindOwner(i);
            for (int k = 0; k < body.ShapeOwnerGetShapeCount(owner); k++)
                if (body.ShapeOwnerGetShapeIndex(owner, k) == i)
                {
                    var box = body.ShapeOwnerGetTransform(owner) * body.ShapeOwnerGetShape(owner, k).GetDebugMesh().GetAabb();
                    one.box = new Bounds(Vector3.From(box.GetCenter()), Vector3.From(box.Size));
                }
        }
    }

    static void Place(GameObject made, Node3D node)
    {
        var t = node.GlobalTransform;
        made.transform.Follow(Vector3.From(t.Origin), Quaternion.From(t.Basis.GetRotationQuaternion()));
    }

    /// <summary>After each physics step: where they are now, how fast they go and what they touch.</summary>
    internal static void Follow()
    {
        foreach (var (made, node) in led) Place(made, node);
        for (int i = 0; i < moving.Count; i++)
        {
            var (body, node) = moving[i];
            body.Mirror(node);
            if (PS.BodyGetShapeCount(body.host.rid) != body.host.shapes.Count) Reshape(body, node);
            if (PS.BodyGetDirectState(body.host.rid) is { } state) body.Heard(state);
        }

        TheirMeshes.Stepped();
    }

    internal static void Forget() { moving.Clear(); led.Clear(); }
}
