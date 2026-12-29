using System;
using Godot;
using Rupture.Editor;

namespace Rupture.Bake;

/// <summary>Has the parts under a RuptureBuilding pre-cut.</summary>
static class BuildingBake
{
    const int SmallerPieces = 4;    // that a loose piece breaks into, for a building whose rubble breaks again

    internal static RuptureStructure Of(RuptureBuilding building, Func<string, float, bool> progress, RuptureStructure into)
    {
        var parts = new BuildingParts(building);
        if (parts.Elements.Count == 0) throw new InvalidOperationException($"{building.Name} has no parts: put a MeshInstance3D under it for each wall, column and slab.");
        Rupture.Baked.BakedStructure baked;
        UnityEditor.EditorUtility.Progress = progress;
        try { baked = StructureBaker.MakeAsset(parts.Elements, parts.Joints(), building.Name, OptionsOf(building)); }
        finally { UnityEditor.EditorUtility.Progress = null; }
        var floating = FloatingParts.Find(baked);
        if (floating.Count > 0) GD.PushWarning($"{building.Name}: {FloatingParts.Describe(baked, floating)}");
        // (Into the one there is, so that what refers to it still does.)
        into ??= new RuptureStructure();
        into.Fill(baked, Array.ConvertAll(baked.physical, m => parts.Matters[m]), StructureBaker.Describe(baked), BuildingStamp.Of(building));
        return into;
    }

    /// <summary>How finely a building is cut.</summary>
    internal static BakeOptions OptionsOf(RuptureBuilding building)
        => new() { pieceMass = MathF.Max(1f, building.PieceMass), maxPieces = Math.Max(1, building.MaxPieces), sectionHeight = MathF.Max(0.5f, building.SectionHeight), glassPieces = Math.Max(0, building.GlassPieces), smallerPieces = RubbleBreaks(building) ? SmallerPieces : 0 };

    /// <summary>Whether its loose pieces are cut once more, for when they are struck again.</summary>
    internal static bool RubbleBreaks(RuptureBuilding building) => building.Asks<Baked.BakedBuilding>().rubbleBreaks;
}
