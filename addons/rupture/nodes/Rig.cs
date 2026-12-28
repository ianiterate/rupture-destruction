using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>The bones of one of the game's skeletons as the shared code sees them. They go where the game's go, as an animation, a ragdoll or a script moves them.</summary>
sealed class Rig
{
    readonly Skeleton3D skeleton;
    readonly Transform root;
    readonly Transform[] bones;

    /// <summary>Initializes a new instance of the <see cref="Rig"/> class.</summary>
    /// <param name="skeleton">The game's.</param>
    /// <param name="root">What its bones hang under.</param>
    internal Rig(Skeleton3D skeleton, Transform root)
    {
        this.skeleton = skeleton;
        this.root = root;
        bones = new Transform[skeleton.GetBoneCount()];
        for (int i = 0; i < bones.Length; i++) bones[i] = new GameObject(skeleton.GetBoneName(i)).transform;
        for (int i = 0; i < bones.Length; i++) bones[i].SetParent(skeleton.GetBoneParent(i) is >= 0 and var above ? bones[above] : root, false);
        Follow();
        // (Told of once a pose is complete, with all that modifies it, just before it is drawn.)
        skeleton.SkeletonUpdated += Follow;
    }

    internal Transform Bone(int i) => bones[i];

    void Follow()
    {
        if (!root) { skeleton.SkeletonUpdated -= Follow; return; }
        for (int i = 0; i < bones.Length; i++) bones[i].Lay(skeleton.GetBonePose(i));
        root.Told();
    }
}
