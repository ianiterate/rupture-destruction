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
        if (look.RoughnessTexture is { } roughs) { RS.MaterialSetParam(m, "roughs", roughs.GetRid()); RS.MaterialSetParam(m, "rough_of", Of(look.RoughnessTextureChannel)); }
        if (look.AOEnabled && look.AOTexture is { } opens)
        {
            RS.MaterialSetParam(m, "opens", opens.GetRid());
            RS.MaterialSetParam(m, "open_of", Of(look.AOTextureChannel));
            RS.MaterialSetParam(m, "open_light", look.AOLightAffect);
        }

        if (look.HeightmapEnabled && look.HeightmapTexture is { } heights) Deep(m, look, heights);
        RS.MaterialSetParam(m, "metal", look.Metallic);
        RS.MaterialSetParam(m, "shine", look.MetallicSpecular);
        RS.MaterialSetParam(m, "tiles", new Godot.Vector2(look.Uv1Scale.X, look.Uv1Scale.Y));
        RS.MaterialSetParam(m, "shift", new Godot.Vector2(look.Uv1Offset.X, look.Uv1Offset.Y));
        return m;
    }

    // (A standard look says its depth in hundredths of a picture's width.)
    static void Deep(Rid m, BaseMaterial3D look, Texture2D heights)
    {
        RS.MaterialSetParam(m, "heights", heights.GetRid());
        RS.MaterialSetParam(m, "deep", look.HeightmapScale * 0.01f / Mathf.Max(look.Uv1Scale.X, 1e-4f));
        RS.MaterialSetParam(m, "layers", look.HeightmapDeepParallax ? new Godot.Vector2(look.HeightmapMinLayers, look.HeightmapMaxLayers) : Godot.Vector2.One);
    }

    static Godot.Vector4 Of(BaseMaterial3D.TextureChannel channel) => channel switch
    {
        BaseMaterial3D.TextureChannel.Green => new(0f, 1f, 0f, 0f),
        BaseMaterial3D.TextureChannel.Blue => new(0f, 0f, 1f, 0f),
        BaseMaterial3D.TextureChannel.Alpha => new(0f, 0f, 0f, 1f),
        BaseMaterial3D.TextureChannel.Grayscale => new(0.3333f, 0.3333f, 0.3333f, 0f),
        _ => new(1f, 0f, 0f, 0f),
    };
}
