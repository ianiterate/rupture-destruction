using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace UnityEngine;

/// <summary>The instances that are used again from frame to frame.</summary>
static class Drawn
{
    static readonly List<Rid> all = new();
    static int used, shownBefore;

    internal static RS.ShadowCastingSetting Shadow(Rendering.ShadowCastingMode m) => m switch
    {
        Rendering.ShadowCastingMode.Off => RS.ShadowCastingSetting.Off, Rendering.ShadowCastingMode.TwoSided => RS.ShadowCastingSetting.DoubleSided,
        Rendering.ShadowCastingMode.ShadowsOnly => RS.ShadowCastingSetting.ShadowsOnly, _ => RS.ShadowCastingSetting.On,
    };

    /// <summary>Draws part of a mesh in this frame. What it returns can be given the numbers of its shader until the frame is drawn.</summary>
    internal static Rid Now(Mesh mesh, int sub, Godot.Material look, Rendering.ShadowCastingMode shadow, Matrix4x4 place, bool ownTangents = false)
    {
        if (used == all.Count) all.Add(Stage.Show(default));
        var one = all[used++];
        RS.InstanceSetBase(one, mesh.Of(sub, ownTangents).GetRid());
        RS.InstanceGeometrySetMaterialOverride(one, look.GetRid());
        RS.InstanceGeometrySetCastShadowsSetting(one, Shadow(shadow));
        RS.InstanceSetTransform(one, place.G);
        RS.InstanceSetVisible(one, true);
        return one;
    }

    /// <summary>The frame is told: what was drawn in the last one and not in this is out of sight.</summary>
    internal static void EndFrame()
    {
        for (int i = used; i < shownBefore; i++) RS.InstanceSetVisible(all[i], false);
        shownBefore = used;
        used = 0;
    }

    internal static void Free()
    {
        foreach (var one in all) Stage.Free(one);
        all.Clear();
        used = shownBefore = 0;
    }
}
