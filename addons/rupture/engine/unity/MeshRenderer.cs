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
    int moves;      // how often it, or what it hangs under, had moved when it was last put in its place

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
            base.shadowCastingMode = value;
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
        for (int i = 0; i < with.Length && i < shape.subMeshCount; i++)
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

    /// <summary>Those that moved since the last frame are drawn where they are now.</summary>
    internal static void FollowAll()
    {
        foreach (var one in all) one.Renew();
    }

    /// <summary>Once a frame: it is drawn as it is now.</summary>
    protected virtual void Renew()
    {
        if (IsStale) Make();
        if (drawn.Count == 0 || !isActiveAndEnabled) return;
        shape.Refresh();
        Follow();
    }

    void Follow()
    {
        int now = transform.Moves;
        if (now == moves) return;
        moves = now;
        var place = transform.localToWorldMatrix.G;
        foreach (var d in drawn) RS.InstanceSetTransform(d, place);
    }

    protected void Free() { foreach (var d in drawn) Stage.Free(d); drawn.Clear(); }
    internal override void OnMade() => all.Add(this);
    internal override void OnShown()
    {
        bool seen = isActiveAndEnabled;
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
