using Godot;
using UnityEngine;
using Material = UnityEngine.Material;
using RS = Godot.RenderingServer;

namespace Rupture;

/// <summary>The pieces of one cut that are in the scene and drawn together: one of each at most.</summary>
sealed class WeldedGroup
{
    static readonly Transform3D Nowhere = new(new Basis(Godot.Vector3.Zero, Godot.Vector3.Zero, Godot.Vector3.Zero), Godot.Vector3.Zero);
    readonly WeldedCut cut;
    readonly Rid shown, skeleton;
    readonly Material[] looks;                  // of each surface, as soon as a piece shows it
    readonly bool[] taken, inSight;
    readonly UnityEngine.Rendering.ShadowCastingMode shadow;
    Godot.Vector3 origin;                       // the bones count from here, so that they are exact far from the middle of the world too
    int left;                                   // how many pieces have a place in it
    int seen;                                   // how many of them are in sight: with none it is not drawn at all, as while they wait for the blow
    bool placed;

    /// <summary>Initializes a new instance of the <see cref="WeldedGroup"/> class.</summary>
    /// <param name="cut">The cut.</param>
    /// <param name="surfaces">How many materials it is drawn in.</param>
    /// <param name="shadow">The shadow of all of it.</param>
    internal WeldedGroup(WeldedCut cut, int surfaces, UnityEngine.Rendering.ShadowCastingMode shadow)
    {
        this.cut = cut;
        this.shadow = shadow;
        looks = new Material[surfaces];
        taken = new bool[cut.Count];
        inSight = new bool[cut.Count];
        skeleton = RS.SkeletonCreate();
        RS.SkeletonAllocateData(skeleton, cut.Count);
        for (int i = 0; i < cut.Count; i++) RS.SkeletonBoneSetTransform(skeleton, i, Nowhere);
        shown = Stage.Show(cut.Mesh.GetRid());
        RS.InstanceAttachSkeleton(shown, skeleton);
        RS.InstanceGeometrySetCastShadowsSetting(shown, Drawn.Shadow(shadow));
        RS.InstanceSetVisible(shown, false);
    }

    /// <summary>Gives a piece its place, if that is free and it is drawn as the others are.</summary>
    /// <param name="bone">Its bone.</param>
    /// <param name="surfaces">Which surface each of its sub-meshes is in.</param>
    /// <param name="worn">Its materials.</param>
    /// <param name="its">Its shadow.</param>
    internal bool Takes(int bone, int[] surfaces, Material[] worn, UnityEngine.Rendering.ShadowCastingMode its)
    {
        if (taken[bone] || its != shadow) return false;
        for (int sub = 0; sub < surfaces.Length; sub++)
            if (surfaces[sub] >= 0 && looks[surfaces[sub]] is { } look && !ReferenceEquals(look, worn[sub])) return false;
        for (int sub = 0; sub < surfaces.Length; sub++)
        {
            if (surfaces[sub] < 0 || looks[surfaces[sub]] is not null) continue;
            looks[surfaces[sub]] = worn[sub];
            RS.InstanceSetSurfaceOverrideMaterial(shown, surfaces[sub], worn[sub].look.GetRid());
        }

        left++;
        return taken[bone] = true;
    }

    /// <summary>A piece is here now.</summary>
    internal void Move(int bone, Transform3D place)
    {
        if (!placed)
        {
            placed = true;
            origin = place.Origin;
            RS.InstanceSetTransform(shown, new Transform3D(Basis.Identity, origin));
        }

        place.Origin -= origin;
        RS.SkeletonBoneSetTransform(skeleton, bone, place);
        if (inSight[bone]) return;
        inSight[bone] = true;
        if (++seen == 1) RS.InstanceSetVisible(shown, true);
    }

    /// <summary>A piece is out of sight.</summary>
    internal void Hide(int bone)
    {
        if (!inSight[bone]) return;
        inSight[bone] = false;
        RS.SkeletonBoneSetTransform(skeleton, bone, Nowhere);
        if (--seen == 0) RS.InstanceSetVisible(shown, false);
    }

    /// <summary>A piece is drawn here no more. With the last one the group goes.</summary>
    internal void Free(int bone)
    {
        taken[bone] = false;
        if (--left > 0) { Hide(bone); return; }
        Stage.Free(shown);
        RS.FreeRid(skeleton);
        cut.Leave(this);
    }
}
