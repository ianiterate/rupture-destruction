using Godot;

namespace UnityEngine;

/// <summary>One of Godot's materials. One that is drawn see-through, or by a shader of the game's own, is not merged with others (see MergedDraw.cs).</summary>
public sealed class Material : Object
{
    // (Held only for as long as the game holds the material.)
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Godot.Material, Material> all = new();
    internal readonly Godot.Material look;
    /// <summary>Its shader reads the tangents a mesh was given, whatever they stand for. (Without this they are worked out anew from how the texture runs.)</summary>
    internal bool ownTangents;
    public Shader shader => Shader.Any;
    public bool enableInstancing = true;
    public int renderQueue = (int)Rendering.RenderQueue.Geometry;
    public Material(Material of) { look = of.look; ownTangents = of.ownTangents; name = of.name; renderQueue = of.renderQueue; }
    internal Material(string name, Godot.Material look)
    {
        this.name = name; this.look = look;
        if (look is not BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.Disabled }) renderQueue = (int)Rendering.RenderQueue.Transparent;
    }

    /// <summary>It shows the colours of a mesh's points.</summary>
    internal bool ShowsVertexColours => look is BaseMaterial3D { VertexColorUseAsAlbedo: true };

    /// <summary>The same one each time for the same of Godot's.</summary>
    internal static Material Of(Godot.Material look)
    {
        if (look is null) return null;
        if (all.TryGetValue(look, out var made)) return made;
        made = new Material(look.ResourceName.Length > 0 ? look.ResourceName : look.ResourcePath.GetFile().GetBaseName(), look);
        all.Add(look, made);
        return made;
    }
}
