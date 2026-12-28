using Godot;

namespace UnityEngine;

/// <summary>One of the game's own meshes. The game goes on drawing it: here it is only switched off when it breaks, and on again.</summary>
sealed class TheirMesh
{
    readonly MeshInstance3D node;
    readonly uint layers;
    readonly GeometryInstance3D.ShadowCastingSetting shadow;

    internal TheirMesh(MeshInstance3D node)
    {
        this.node = node;
        layers = node.Layers;
        shadow = node.CastShadow;
    }

    /// <summary>The shadow it casts while it is there.</summary>
    internal Rendering.ShadowCastingMode Shadow => shadow switch
    {
        GeometryInstance3D.ShadowCastingSetting.Off => Rendering.ShadowCastingMode.Off,
        GeometryInstance3D.ShadowCastingSetting.DoubleSided => Rendering.ShadowCastingMode.TwoSided,
        _ => Rendering.ShadowCastingMode.On,
    };

    /// <summary>The looks of its surfaces, one after another.</summary>
    /// <param name="plain">For a surface that has none.</param>
    internal Material[] Looks(Material plain)
    {
        var looks = new Material[node.Mesh.GetSurfaceCount()];
        for (int i = 0; i < looks.Length; i++) looks[i] = node.GetActiveMaterial(i) is { } look ? Material.Of(look) : plain;
        return looks;
    }

    internal void Show(bool seen)
    {
        if (!GodotObject.IsInstanceValid(node)) return;
        // (Not its Visible: what hangs under it, a lamp on a wall, is no part of it.)
        node.Layers = seen ? layers : 0;
        node.CastShadow = seen ? shadow : GeometryInstance3D.ShadowCastingSetting.Off;
    }
}
