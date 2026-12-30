using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace UnityEngine;

/// <summary>A mesh with a material for each sub-mesh. It is taken over as its materials are given, so the mesh comes first.</summary>
public class MeshRenderer : Renderer
{
    static readonly List<MeshRenderer> all = new();
    readonly List<Rid> drawn = new();
    Mesh shape;     // that is drawn
    Rupture.WeldedGroup group;      // it is drawn as part of this, moved by a bone; null: by itself
    int bone;
    int moves;      // how often it, or what it hangs under, had moved when it was last put in its place

    /// <summary>It is drawn as part of one mesh, with the other pieces of its object.</summary>
    internal bool IsTogether => group is not null;

    /// <summary>Its object has another mesh than the one that is drawn.</summary>
    internal bool IsStale { get; set; }

    public override Bounds bounds => GetComponent<MeshFilter>()?.sharedMesh is { } mesh && mesh ? Rupture.Geometry.Across(mesh.bounds, transform.localToWorldMatrix) : base.bounds;

    public override Bounds localBounds => GetComponent<MeshFilter>()?.sharedMesh is { } mesh && mesh ? mesh.bounds : default;

    public override Rendering.ShadowCastingMode shadowCastingMode
    {
        get
        {
            return base.shadowCastingMode;
        }

        set
        {
            bool other = base.shadowCastingMode != value;
            base.shadowCastingMode = value;
            if (group is not null && other) Make();
            foreach (var d in drawn) RS.InstanceGeometrySetCastShadowsSetting(d, Drawn.Shadow(value));
        }
    }

    public override Material[] sharedMaterials
    {
        get
        {
            return looks;
        }

        set
        {
            looks = value;
            Make();
        }
    }

    /// <summary>Draws the mesh its object has now.</summary>
    protected virtual void Make()
    {
        Free();
        IsStale = false;
        shape = GetComponent<MeshFilter>().sharedMesh;
        if (!shape) return;
        var with = sharedMaterials;
        if (IsEven(transform.lossyScale)) group = shape.Welded?.Seat(shape, with, shadowCastingMode, out bone);
        for (int i = 0; group is null && i < with.Length && i < shape.subMeshCount; i++)
        {
            if (!with[i]) continue;
            var one = Stage.Show(shape.Of(i, with[i].ownTangents).GetRid());
            RS.InstanceGeometrySetMaterialOverride(one, with[i].look.GetRid());
            RS.InstanceGeometrySetCastShadowsSetting(one, Drawn.Shadow(shadowCastingMode));
            RS.InstanceSetVisible(one, isActiveAndEnabled);
            drawn.Add(one);
        }

        moves = -1;
        Follow();
    }

    // As wide as high as deep, and no mirror image: a bone turns the light on anything else the wrong way.
    static bool IsEven(Vector3 scale) => scale.x > 0f && Mathf.Abs(scale.y - scale.x) < scale.x * 1e-3f && Mathf.Abs(scale.z - scale.x) < scale.x * 1e-3f;

    /// <summary>Those that moved since the last frame are drawn where they are now.</summary>
    internal static void FollowAll()
    {
        foreach (var one in all) one.Renew();
    }

    /// <summary>Once a frame: it is drawn as it is now.</summary>
    protected virtual void Renew()
    {
        if (IsStale || (group is not null && shape.Welded is null)) Make();
        if ((drawn.Count == 0 && group is null) || !isActiveAndEnabled) return;
        shape.Refresh();
        Follow();
    }

    void Follow()
    {
        int now = transform.Moves;
        if (now == moves) return;
        moves = now;
        if (group is not null)
        {
            if (isActiveAndEnabled) group.Move(bone, transform.localToWorldMatrix.G);
            return;
        }

        var place = transform.localToWorldMatrix.G;
        foreach (var d in drawn) RS.InstanceSetTransform(d, place);
    }

    protected void Free()
    {
        foreach (var d in drawn) Stage.Free(d);
        drawn.Clear();
        group?.Free(bone);
        group = null;
    }

    internal override void OnMade() => all.Add(this);
    internal override void OnShown()
    {
        bool seen = isActiveAndEnabled;
        if (group is not null) { moves = -1; if (!seen) group.Hide(bone); }
        if (seen) Follow();
        foreach (var d in drawn) RS.InstanceSetVisible(d, seen);
    }
    internal override void OnGone() { if (isGone) return; Free(); all.Remove(this); base.OnGone(); }
    internal override void CopyTo(GameObject made)
    {
        var copy = made.AddComponent<MeshRenderer>();
        copy.shadowCastingMode = shadows;
        copy.sharedMaterials = looks;
        copy.enabled = enabled;
    }
}
