using System.Collections.Generic;
using System.Linq;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>The meshes under a <see cref="RuptureObject"/> as one thing that stands in the scene, and moves with its node or moves that along.</summary>
sealed class ObjectBody
{
    readonly Node3D node;
    readonly List<MeshInstance3D> meshes;       // the first is the object itself, the others break with it
    readonly List<(MeshInstance3D mesh, float wholeBelow)> decorations;
    Transform3D nodeFromMesh;                   // where the node is, seen from its first mesh, at its real size
    GameObject made;
    Rigidbody body;
    SkinnedBody skinned;                        // null: it has no skeleton
    Transform3D last;

    ObjectBody(Node3D node, List<MeshInstance3D> meshes, List<(MeshInstance3D mesh, float wholeBelow)> decorations)
    {
        this.node = node;
        this.meshes = meshes;
        this.decorations = decorations;
    }

    /// <summary>What there is under a node; null if there is no mesh.</summary>
    internal static ObjectBody Of(Node3D node)
    {
        var found = new List<MeshInstance3D>();
        var decorations = new List<(MeshInstance3D mesh, float wholeBelow)>();
        Gather(node, null, found, decorations);
        if (found.Count == 0) return null;
        // (One that a skeleton moves comes first: the object is where that is.)
        int moved = found.FindIndex(mesh => SkinnedBody.SkeletonOf(mesh) != null);
        if (moved > 0) (found[0], found[moved]) = (found[moved], found[0]);
        return new ObjectBody(node, found, decorations);
    }

    // (worn: what marks all that is below as decoration.)
    static void Gather(Node under, RuptureDecoration worn, List<MeshInstance3D> into, List<(MeshInstance3D mesh, float wholeBelow)> decorations)
    {
        foreach (var child in under.GetChildren())
        {
            if (child is RuptureNode || child is Node3D { Visible: false } || Bake.BuildingParts.MarkOf(child) is { Ignore: true }) continue;
            var decoration = RuptureDecoration.On(child) ?? worn;
            if (child is MeshInstance3D { Mesh: not null } part)
            {
                if (decoration == null) into.Add(part);
                else decorations.Add((part, decoration.WholeBelow));
            }

            Gather(child, decoration, into, decorations);
        }
    }

    /// <summary>All its meshes, but for what decorates it; the first is the object itself.</summary>
    internal IReadOnlyList<MeshInstance3D> Meshes => meshes;

    /// <summary>Whether bones move it.</summary>
    internal bool HasSkeleton => SkinnedBody.SkeletonOf(meshes[0]) != null;

    /// <summary>The other meshes, once it stands.</summary>
    internal List<UnityEngine.Renderer> Others { get; } = new();

    /// <summary>A number that is another once a mesh or a marker under the node is another, or elsewhere.</summary>
    internal static int Look(Node under)
    {
        var all = default(System.HashCode);
        foreach (var child in under.GetChildren())
        {
            if (child is Node3D placed) all.Add(placed.Transform);
            if (child is MeshInstance3D shown) all.Add(shown.Mesh);
            if (child is RuptureDecoration mark) all.Add(mark.WholeBelow);
            all.Add(Look(child));
        }

        return all.ToHashCode();
    }

    /// <summary>Makes it, without anything solid: only its shape and looks.</summary>
    /// <param name="wakes">Whether it is ever in play.</param>
    internal GameObject Stand(bool wakes)
    {
        made = new GameObject(node.Name) { Node = node };
        made.SetActive(wakes);
        Place(node.IsInsideTree() ? node.GlobalTransform : node.Transform);
        if (SkinnedBody.SkeletonOf(meshes[0]) != null)
        {
            skinned = new SkinnedBody(node, made, All);
            return made;
        }

        Give(made, meshes[0]);
        for (int i = 1; i < meshes.Count; i++) Others.Add(Beside(meshes[i]));
        foreach (var (mesh, wholeBelow) in decorations) Beside(mesh).gameObject.AddComponent<BreakableDecoration>().wholeBelow = wholeBelow;
        return made;
    }

    IEnumerable<MeshInstance3D> All => meshes.Concat(decorations.Select(d => d.mesh));

    // Another mesh, where it is beside the first.
    TheirRenderer Beside(MeshInstance3D mesh)
    {
        var other = new GameObject(mesh.Name);
        other.transform.SetParent(made.transform, false);
        var place = Pose(Seen(meshes[0], node)).AffineInverse() * Seen(mesh, node);
        var size = made.transform.localScale;
        var at = UnityEngine.Vector3.From(place.Origin);
        other.transform.SetLocalPositionAndRotation(new UnityEngine.Vector3(at.x / size.x, at.y / size.y, at.z / size.z), Turn(place));
        var own = place.Basis.Scale;
        other.transform.localScale = new UnityEngine.Vector3(own.X / size.x, own.Y / size.y, own.Z / size.z);
        return Give(other, mesh);
    }

    /// <summary>Makes it for play: solid, and if it moves with a body.</summary>
    internal GameObject Enter(bool moves)
    {
        Stand(true);
        // (The bodies that came with its meshes: its own takes their place.)
        foreach (var part in All) foreach (var child in part.GetChildren()) if (child is CollisionObject3D theirs) { theirs.CollisionLayer = 0; theirs.CollisionMask = 0; }
        if (moves) body = made.AddComponent<Rigidbody>();
        skinned?.MakeSolid();
        foreach (var filter in made.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.TryGetComponent<BreakableDecoration>(out _)) continue;
            var solid = filter.gameObject.AddComponent<MeshCollider>();
            solid.convex = moves;       // (what stands fast is as hollow as it looks)
            solid.sharedMesh = filter.sharedMesh;
        }

        // (What it is part of, a character with a capsule of its own, does not bump into it.)
        for (var up = node.GetParent(); up != null; up = up.GetParent())
            if (up is PhysicsBody3D theirs) foreach (var solid in made.GetComponentsInChildren<Collider>()) Physics.KeepApart(solid, theirs);
        return made;
    }

    /// <summary>It is no longer in play.</summary>
    internal void Leave()
    {
        if (made) UnityEngine.Object.Destroy(made);
        made = null;
    }

    /// <summary>How much of it there is, all its meshes together, m3.</summary>
    internal float Volume
    {
        get
        {
            float all = 0f;
            foreach (var filter in made.GetComponentsInChildren<MeshFilter>())
            {
                var size = filter.transform.lossyScale;
                all += MeshSlicer.Volume(filter.sharedMesh) * System.MathF.Abs(size.x * size.y * size.z);
            }

            return all;
        }
    }

    /// <summary>What it weighs, kg.</summary>
    internal void Weigh(float mass) { if (body) body.mass = System.MathF.Max(0.01f, mass); }

    static TheirRenderer Give(GameObject to, MeshInstance3D from)
    {
        to.AddComponent<MeshFilter>().sharedMesh = UnityEngine.MeshReader.Read(from.Mesh, from.Name);
        var look = to.AddComponent<TheirRenderer>();
        look.Take(from, UnityEngine.Material.Of(UsualLooks.Plain));
        return look;
    }

    /// <summary>The game moved the node: the object goes along.</summary>
    internal void Lead()
    {
        if (!made) return;
        Move();
        skinned?.Lead();
    }

    /// <summary>It is where its node is, whatever its bones do.</summary>
    internal void Move() { if (made && !node.GlobalTransform.IsEqualApprox(last)) Place(node.GlobalTransform); }

    /// <summary>The object moved by itself: the node goes along.</summary>
    internal void Follow()
    {
        if (!made) return;
        var t = made.transform;
        var size = node.GlobalBasis.Scale;
        var place = new Transform3D(new Basis(t.rotation.G), t.position.G) * nodeFromMesh;
        node.GlobalTransform = new Transform3D(place.Basis.Orthonormalized().ScaledLocal(size), place.Origin);
        last = node.GlobalTransform;
    }

    void Place(Transform3D at)
    {
        last = at;
        var place = at * Seen(meshes[0], node);
        nodeFromMesh = Pose(place).AffineInverse() * Pose(at);
        made.transform.SetPositionAndRotation(UnityEngine.Vector3.From(place.Origin), Turn(place));
        var size = place.Basis.Scale;
        made.transform.localScale = UnityEngine.Vector3.From(size);
    }

    /// <summary>The node, seen from its first mesh.</summary>
    internal Transform3D Frame => Seen(meshes[0], node).AffineInverse();

    /// <summary>A point of the node's own space in that of the mesh.</summary>
    internal UnityEngine.Vector3 Within(UnityEngine.Vector3 point) => UnityEngine.Vector3.From(Frame * point.G);

    /// <summary>A box of the node's own space in that of the mesh.</summary>
    internal Bounds Within(Bounds box)
    {
        var there = Frame * new Aabb(box.min.G, box.size.G);
        return new Bounds(UnityEngine.Vector3.From(there.GetCenter()), UnityEngine.Vector3.From(there.Size));
    }

    /// <summary>The Marker3D nodes under it: the points of the Custom pattern, and the planes of Slices, each square to the marker's up.</summary>
    internal void Marks(Node3D under, BreakableObject to)
    {
        foreach (var child in under.GetChildren())
        {
            if (child is not Marker3D mark) continue;
            var place = Frame * mark.Transform;
            to.points.Add(UnityEngine.Vector3.From(place.Origin));
            to.slices.Add(new UnityEngine.Pose(UnityEngine.Vector3.From(place.Origin), Turn(place)));
        }
    }

    static UnityEngine.Quaternion Turn(Transform3D of) => UnityEngine.Quaternion.From(of.Basis.Orthonormalized().GetRotationQuaternion());

    // The same place and turn, at its real size.
    static Transform3D Pose(Transform3D of) => new(of.Basis.Orthonormalized(), of.Origin);

    /// <summary>Where a node is, seen from another above it.</summary>
    // (Step by step, not by way of the world: it need not be in a scene.)
    internal static Transform3D Seen(Node3D part, Node above)
    {
        var place = part.Transform;
        for (var up = part.GetParent(); up != above; up = up.GetParent()) if (up is Node3D between) place = between.Transform * place;
        return place;
    }

    /// <summary>Where a node is in its scene, also when that is only looked through and nothing of it is in the tree.</summary>
    internal static Transform3D InScene(Node3D one) => one.IsInsideTree() ? one.GlobalTransform : Seen(one, null);
}
