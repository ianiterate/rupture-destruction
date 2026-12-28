using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Draws marks and cracks over whatever a thing is drawn with. On what is solid one only darkens and brightens what is there,
/// so the surface's own light, shadow and colour stay in it. In glass it is a picture of its own.
/// </summary>
static class MarkDrawing
{
    /// <summary>The ways there are to draw them: which part of a mesh, and which material.</summary>
    internal const int MarkOnSolid = 0, MarkInGlass = 1, CrackInSolid = 2, CrackInGlass = 3;

    static readonly string[] shaders = { "marks", "marks_in_glass", "cracks", "cracks_in_glass" };
    // (Over what is solid before anything else that is seen through; in glass after the glass itself.)
    static readonly int[] order = { -40, 2, -41, 1 };
    static readonly UnityEngine.Material[] materials = new UnityEngine.Material[4];
    static Godot.Vector4 lit;

    /// <summary>The material that marks or cracks are drawn with.</summary>
    /// <param name="sub">Which way they are drawn.</param>
    internal static UnityEngine.Material MaterialOf(int sub)
    {
        if (materials[sub] is null) Dress(sub);
        return materials[sub];
    }

    /// <summary>Makes the materials for cracks now: the first crack comes with a blow, when there is no time for that.</summary>
    internal static void Prepare()
    {
        MaterialOf(CrackInSolid);
        MaterialOf(CrackInGlass);
    }

    /// <summary>Draws one part of a mesh of marks or cracks for this frame.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="sub">Which part: the way it is drawn.</param>
    /// <param name="at">Where it is.</param>
    /// <param name="layer">Unity's layer: here it is seen wherever what bears it is.</param>
    internal static void Draw(UnityEngine.Mesh mesh, int sub, Matrix4x4 at, int layer) =>
        Drawn.Now(mesh, sub, MaterialOf(sub).look, UnityEngine.Rendering.ShadowCastingMode.Off, at, true);

    /// <summary>The marks have another look from now on. (The same materials get it: merged rubble is drawn with them too.)</summary>
    internal static void Renew()
    {
        for (int sub = MarkOnSolid; sub <= MarkInGlass; sub++) if (materials[sub] is not null) Dress(sub);
    }

    static void Dress(int sub)
    {
        materials[sub] ??= new UnityEngine.Material("Rupture marks", new ShaderMaterial { Shader = Looks.Shader(shaders[sub]), RenderPriority = order[sub] }) { ownTangents = true };
        if (sub >= CrackInSolid) return;
        var look = (ShaderMaterial)materials[sub].look;
        var own = RuptureMarks.Sheet?.look as ShaderMaterial;
        look.SetShaderParameter("sheet", Own(own, "sheet") ?? Looks.Picture("marks"));
        look.SetShaderParameter("hollows", Own(own, "hollows") ?? Looks.Picture("marks_normal"));
        if (sub != MarkOnSolid) return;
        lit = Sun.Now;
        look.SetShaderParameter("sun", lit);
    }

    static Texture2D Own(ShaderMaterial sheet, string name) => sheet?.GetShaderParameter(name).As<Texture2D>();

    /// <summary>Every frame: where the light comes from, for the hollows in a mark.</summary>
    internal static void FollowLight()
    {
        if (materials[MarkOnSolid] is null) return;
        var now = Sun.Now;
        if (now.IsEqualApprox(lit)) return;
        lit = now;
        ((ShaderMaterial)materials[MarkOnSolid].look).SetShaderParameter("sun", now);
    }

    internal static void Forget()
    {
        foreach (var one in materials) one?.look.Dispose();
        System.Array.Clear(materials);
    }
}
