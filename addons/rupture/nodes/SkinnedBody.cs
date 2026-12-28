using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;
using UnityEngine;

namespace Rupture;

/// <summary>
/// The meshes of an object that has a skeleton, as one mesh that its bones move: those of the skeleton, those that hang on a
/// bone (a hat on a BoneAttachment3D), and those that are only beside them.
/// </summary>
sealed class SkinnedBody
{
    const float Thinnest = 0.001f;      // thinner than this, m, and what a bone moves is not solid

    readonly Node3D under;
    readonly GameObject made;
    readonly SkinnedMeshRenderer shown;
    readonly List<(Node3D node, Transform transform)> followers = new();
    readonly List<(Skeleton3D skeleton, Transform root, Rig rig)> rigs = new();
    readonly SkinWelder welder = new();

    /// <summary>Initializes a new instance of the <see cref="SkinnedBody"/> class.</summary>
    /// <param name="under">The node of the object.</param>
    /// <param name="made">What stands for it, where the first of the meshes is.</param>
    /// <param name="meshes">The meshes.</param>
    internal SkinnedBody(Node3D under, GameObject made, IEnumerable<MeshInstance3D> meshes)
    {
        this.under = under;
        this.made = made;
        shown = made.AddComponent<SkinnedMeshRenderer>();
        foreach (var mesh in meshes) Add(mesh);
        shown.bones = welder.Bones;
        shown.sharedMesh = welder.Weld(made.name);
    }

    /// <summary>The skeleton that moves a mesh; null if none does.</summary>
    internal static Skeleton3D SkeletonOf(MeshInstance3D mesh)
        => !mesh.Skeleton.IsEmpty && mesh.GetNodeOrNull(mesh.Skeleton) is Skeleton3D skeleton && SkinWelder.HasWeights(mesh.Mesh) ? skeleton : null;

    /// <summary>What is beside the first mesh goes where the game has it now.</summary>
    internal void Lead() { foreach (var (node, transform) in followers) Place(transform, node); }

    /// <summary>What each bone moves becomes solid.</summary>
    internal void MakeSolid()
    {
        var points = shown.PointsOfBones();
        for (int b = 0; b < points.Length; b++)
        {
            if (points[b] == null) continue;
            var corners = new List<UnityEngine.Vector3>();
            HullCorners.AddTo(corners, points[b].ToArray());
            var hull = new UnityEngine.Mesh { name = "Hull", vertices = corners.ToArray() };
            hull.RecalculateBounds();
            var size = hull.bounds.size;
            if (corners.Count < 4 || MathF.Min(size.x, MathF.Min(size.y, size.z)) < Thinnest) continue;
            var solid = shown.bones[b].gameObject.AddComponent<MeshCollider>();
            solid.convex = true;
            solid.sharedMesh = hull;
        }
    }

    void Add(MeshInstance3D mesh)
    {
        shown.Take(mesh, UnityEngine.Material.Of(UsualLooks.Plain));
        if (SkeletonOf(mesh) is { } skeleton)
        {
            var rig = RigOf(skeleton, mesh);
            var skin = mesh.Skin ?? skeleton.CreateSkinFromRestTransforms();
            welder.Add(mesh, skin.GetBindCount(), i => (rig.Bone(BoneOf(skin, i, skeleton)), Matrix4x4.From(skin.GetBindPose(i))));
            return;
        }

        if (HangsOn(mesh) is { Skeleton: { } of } hook)
        {
            var place = new GameObject(mesh.Name).transform;
            place.SetParent(RigOf(of, of).Bone(hook.Bone), false);
            place.Lay(ObjectBody.Seen(mesh, hook.On));
            place.Told();
            welder.Add(mesh, place);
            return;
        }

        welder.Add(mesh, Follower(mesh));
    }

    // (By its name where it has one, as Godot does it.)
    static int BoneOf(Skin skin, int bind, Skeleton3D skeleton)
    {
        string name = skin.GetBindName(bind);
        return Math.Max(0, string.IsNullOrEmpty(name) ? skin.GetBindBone(bind) : skeleton.FindBone(name));
    }

    // The bone that a mesh hangs on, by way of a BoneAttachment3D above it.
    (Skeleton3D Skeleton, int Bone, BoneAttachment3D On)? HangsOn(Node mesh)
    {
        for (var up = mesh.GetParent(); up != null && up != under; up = up.GetParent())
            if (up is BoneAttachment3D { BoneIdx: >= 0 } hook && hook.GetSkeleton() is { } skeleton) return (skeleton, hook.BoneIdx, hook);
        return null;
    }

    // (A skeleton moves its meshes where each of them is, not where it is itself: most often that is the same.)
    Rig RigOf(Skeleton3D skeleton, Node3D at)
    {
        var place = Seen(at);
        foreach (var (of, root, rig) in rigs) if (of == skeleton && Seen(followers.Find(f => ReferenceEquals(f.transform, root)).node).IsEqualApprox(place)) return rig;
        var foot = Follower(at);
        var fresh = new Rig(skeleton, foot);
        rigs.Add((skeleton, foot, fresh));
        return fresh;
    }

    Transform Follower(Node3D node)
    {
        var transform = new GameObject(node.Name).transform;
        transform.SetParent(made.transform, false);
        followers.Add((node, transform));
        Place(transform, node);
        return transform;
    }

    void Place(Transform transform, Node3D node)
    {
        transform.Lay(Seen(node));
        transform.Told();
    }

    // Where a node is, seen from the first of the meshes.
    Transform3D Seen(Node3D node) => ObjectBody.Seen(followers.Count > 0 ? followers[0].node : node, under).AffineInverse() * ObjectBody.Seen(node, under);
}
