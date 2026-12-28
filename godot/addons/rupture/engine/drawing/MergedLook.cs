using Godot;
using RS = Godot.RenderingServer;

namespace Rupture.Baked;

/// <summary>A material for merged drawing that looks like a standard one.</summary>
static class MergedLook
{
    internal static Rid For(UnityEngine.Material material, MergedShapes pool)
    {
        var look = (BaseMaterial3D)material.look;
        var m = RS.MaterialCreate();
        RS.MaterialSetShader(m, Looks.Shader("merged").GetRid());
        RS.MaterialSetParam(m, "pool", pool.Picture);
        if (look.VertexColorUseAsAlbedo) { RS.MaterialSetParam(m, "tints", pool.Tints); RS.MaterialSetParam(m, "tinted", look.VertexColorIsSrgb ? 2 : 1); }
        RS.MaterialSetParam(m, "colour", look.AlbedoColor);
        if (look.AlbedoTexture is { } colours) RS.MaterialSetParam(m, "colours", colours.GetRid());
        if (look.NormalEnabled && look.NormalTexture is { } bumps) { RS.MaterialSetParam(m, "bumps", bumps.GetRid()); RS.MaterialSetParam(m, "bump", look.NormalScale); }
        RS.MaterialSetParam(m, "rough", look.Roughness);
        RS.MaterialSetParam(m, "metal", look.Metallic);
        RS.MaterialSetParam(m, "shine", look.MetallicSpecular);
        RS.MaterialSetParam(m, "tiles", new Godot.Vector2(look.Uv1Scale.X, look.Uv1Scale.Y));
        RS.MaterialSetParam(m, "shift", new Godot.Vector2(look.Uv1Offset.X, look.Uv1Offset.Y));
        return m;
    }
}
