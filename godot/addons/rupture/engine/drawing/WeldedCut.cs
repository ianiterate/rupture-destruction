using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using UnityEngine;
using Material = UnityEngine.Material;

namespace Rupture;

/// <summary>
/// The pieces of one cut in one Godot mesh: a surface for each material, and a bone for each piece. One object that broke is
/// then a draw for each material, and not one for each piece in each. The materials are the game's own, so it looks the same.
/// </summary>
sealed class WeldedCut : IDisposable
{
    readonly Dictionary<UnityEngine.Mesh, int> bones = new();   // of the pieces that are still as they were cut
    readonly List<Material> looks = new();                      // of each surface
    readonly List<WeldedGroup> groups = new();
    readonly ArrayMesh mesh = new();
    readonly int[][] surfaces;                                  // per bone: which surface each sub-mesh is in, or -1 for an empty one
    Task making;

    WeldedCut(List<UnityEngine.Mesh> meshes) => surfaces = new int[meshes.Count][];

    /// <summary>How many pieces there are.</summary>
    internal int Count => surfaces.Length;

    /// <summary>Its Godot mesh.</summary>
    internal ArrayMesh Mesh
    {
        get
        {
            making?.Wait();
            making = null;
            return mesh;
        }
    }

    /// <summary>
    /// Whether a thing drawn in this looks the same when it is part of a larger mesh and a bone moves it. Not one that is seen
    /// through (those are drawn from far to near), nor one that asks where its object is.
    /// </summary>
    internal static bool Fits(Material look) => look is not null && !look.ownTangents && look.look is BaseMaterial3D
    {
        Transparency: BaseMaterial3D.TransparencyEnum.Disabled, BlendMode: BaseMaterial3D.BlendModeEnum.Mix, BillboardMode: BaseMaterial3D.BillboardModeEnum.Disabled,
        DistanceFadeMode: BaseMaterial3D.DistanceFadeModeEnum.Disabled, Uv1Triplanar: false, UV2Triplanar: false, FixedSize: false, NoDepthTest: false, NextPass: null, RenderPriority: 0,
    };

    /// <summary>Welds the pieces of a cut. False: they are to be drawn one by one.</summary>
    /// <param name="meshes">What each piece is drawn as.</param>
    /// <param name="worn">The materials each will be drawn in.</param>
    internal static bool Make(List<UnityEngine.Mesh> meshes, Func<int, Material[]> worn)
    {
        var cut = new WeldedCut(meshes);
        var parts = new List<List<(UnityEngine.Mesh mesh, int sub, int bone)>>();
        for (int i = 0; i < meshes.Count; i++)
        {
            // (Pieces that were saved are shared by all objects of that cut: the first has welded them.)
            if (!meshes[i] || meshes[i].Welded is not null || !cut.Place(meshes[i], i, worn(i), parts)) { cut.Dispose(); return false; }
        }

        if (parts.Count == 0) { cut.Dispose(); return false; }
        foreach (var (piece, _) in cut.bones) piece.Welded = cut;
        // (The mesh itself is made here, by the game's own thread: only what is in it is another's work.)
        cut.mesh.GetRid();
        cut.making = Task.Run(() => { foreach (var one in parts) MeshMaker.Weld(cut.mesh, one); });
        return true;
    }

    bool Place(UnityEngine.Mesh piece, int bone, Material[] worn, List<List<(UnityEngine.Mesh mesh, int sub, int bone)>> parts)
    {
        var of = surfaces[bone] = new int[piece.subMeshCount];
        Array.Fill(of, -1);
        for (int sub = 0; sub < of.Length; sub++)
        {
            if (piece.GetIndexCount(sub) == 0) continue;
            if (sub >= worn.Length || !Fits(worn[sub])) return false;
            int surface = looks.IndexOf(worn[sub]);
            if (surface < 0) { surface = looks.Count; looks.Add(worn[sub]); parts.Add(new()); }
            of[sub] = surface;
            parts[surface].Add((piece, sub, bone));
        }

        return bones.TryAdd(piece, bone);
    }

    /// <summary>A place for a piece among those that are drawn together, out of sight at first. Null: it is drawn by itself.</summary>
    /// <param name="piece">What it is drawn as.</param>
    /// <param name="worn">The materials it is drawn in.</param>
    /// <param name="shadow">Its shadow.</param>
    /// <param name="bone">Which bone moves it.</param>
    internal WeldedGroup Seat(UnityEngine.Mesh piece, Material[] worn, UnityEngine.Rendering.ShadowCastingMode shadow, out int bone)
    {
        if (!bones.TryGetValue(piece, out bone)) return null;
        var of = surfaces[bone];
        for (int sub = 0; sub < of.Length; sub++)
            if (of[sub] >= 0 && (sub >= worn.Length || !Fits(worn[sub]))) return null;
        foreach (var group in groups) if (group.Takes(bone, of, worn, shadow)) return group;
        var one = new WeldedGroup(this, looks.Count, shadow);
        groups.Add(one);
        return one.Takes(bone, of, worn, shadow) ? one : null;
    }

    /// <summary>A piece has another shape from now on, or is gone. (Those of it that are in sight look to that themselves.)</summary>
    internal void Leave(UnityEngine.Mesh piece)
    {
        // (The mesh may still be read for the weld.)
        _ = Mesh;
        bones.Remove(piece);
        End();
    }

    /// <summary>A group has nothing left to draw.</summary>
    internal void Leave(WeldedGroup group)
    {
        groups.Remove(group);
        End();
    }

    void End() { if (bones.Count == 0 && groups.Count == 0) Dispose(); }

    /// <summary>Its Godot mesh goes.</summary>
    public void Dispose() => mesh.Dispose();
}
