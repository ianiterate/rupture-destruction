using System.Collections.Generic;
using Godot;
using Rupture.Bake;
using Rupture.Editor;

namespace Rupture;

/// <content>The checks of the buildings, as they stand in the scene and as they are baked.</content>
public static partial class RuptureChecker
{
    static void CheckBuilding(RuptureBuilding building, List<RuptureFinding> found)
    {
        const float Same = 1e-3f;
        if (Under<MeshInstance3D>(building) == null && building.Structure == null)
        {
            found.Wrong(building, $"{building.Name}: put its parts under it, each wall, column and slab a MeshInstance3D of its own. Then press Bake.");
            return;
        }

        if (building.Structure is not { Data.Length: > 0 })
            found.Wrong(building, $"{building.Name}: it is not baked, so it does not break. Press Bake.", fixes => fixes.Bake(building));
        else if (IsOutOfDate(building))
            found.Doubtful(building, $"{building.Name}: its parts changed since it was baked, so it breaks as it was before. Press Bake.", fixes => fixes.Bake(building));
        if (building.IsInsideTree() && (building.GlobalBasis.Scale - Vector3.One).Length() > Same)
            found.Wrong(building, $"{building.Name}: it, or a node it is under, is scaled, and in play it stands at its own size. Give it a scale of 1 and scale its parts, then press Bake.");
    }

    /// <summary>Whether a building was changed since it was baked. (One from before bakes knew what they were made from: no.)</summary>
    internal static bool IsOutOfDate(RuptureBuilding building)
        => building.Structure is { Stamp.Length: > 0 } baked && Under<MeshInstance3D>(building) != null && baked.Stamp != BuildingStamp.Of(building);

    // What holds it up. (All of its meshes are read for it, so it is no part of the warnings that Godot asks for time and again.)
    static void CheckStanding(RuptureBuilding building, List<RuptureFinding> found)
    {
        var parts = new BuildingParts(building);
        if (parts.Elements.Count == 0) return;
        var joints = parts.Joints();
        var joined = new HashSet<int>();
        bool grounded = false;
        foreach (var joint in joints)
        {
            joined.Add(joint.a);
            if (joint.b >= 0) joined.Add(joint.b);
            else grounded = true;
        }

        if (!grounded)
            found.Wrong(building, $"{building.Name}: none of its parts stands on the ground, so all of it falls as the game starts. Raise Ground Height, or put a RuptureElement with Foundation on under its base.");
        // (Baked as it stands, what floats is known from the bake itself, down to the pieces.)
        if (building.Structure?.Read() is { } baked && !IsOutOfDate(building))
        {
            var floating = FloatingParts.Find(baked);
            if (floating.Count > 0) found.Doubtful(building, $"{building.Name}: {FloatingParts.Describe(baked, floating)}");
            var asked = building.Asks<Baked.BakedBuilding>();
            if (asked.mergeDraws && UnmergedParts.Of(baked).ToMend is { } unmerged) found.Doubtful(building, $"{building.Name}: {unmerged}");
            if (asked.largeToSmall && !baked.KnowsStoreys)
                found.Doubtful(building, $"{building.Name}: Large To Small is on, but it was baked before a bake found its storeys and rooms, so it breaks as if that were off. Press Bake.", fixes => fixes.Bake(building));
            if (asked.looseBricksFall && BrickSpans.Describe(baked) is { } spans) found.Doubtful(building, $"{building.Name}: {spans}");
            if (asked.rubbleBreaks && !baked.HasSmallerPieces)
                found.Doubtful(building, $"{building.Name}: Rubble Breaks is on, but it was baked with that off, so a loose piece that is struck goes to crumbs at once and not into smaller pieces first. Press Bake.", fixes => fixes.Bake(building));
            return;
        }

        var loose = new List<MeshInstance3D>();
        for (int i = 0; i < parts.From.Count; i++) if (!joined.Contains(i)) loose.Add(parts.From[i]);
        if (loose.Count > 0)
            found.Doubtful(loose[0], $"{building.Name}: {loose.Count} of its parts touch nothing and fall as the game starts, {loose[0].Name} for one. Move them into contact, or raise Contact Gap.");
    }

    static void CheckLayers(RuptureLayers one, List<RuptureFinding> found)
    {
        if (one.Wall is not { } wall) { found.Wrong(one, $"{one.Name}: it has no mesh, so there is nothing to part. Put a MeshInstance3D under it."); return; }
        if (ObjectBody.Of(one).Meshes.Count > 1) found.Doubtful(one, $"{one.Name}: only the first mesh under it, {wall.Name}, is parted into layers. Give each wall a node of its own.");
        float thick = 0f;
        foreach (var layer in one.Layers) if (layer != null) thick += layer.Thickness; else found.Wrong(one, $"{one.Name}: one of its layers is empty. Take it out of the list, or make it a RuptureWallLayer.");
        var size = wall.Mesh.GetAabb().Size * ObjectBody.InScene(wall).Basis.Scale;
        float wide = Mathf.Min(size.X, Mathf.Min(size.Y, size.Z));
        if (thick > wide * 1.001f) found.Doubtful(one, $"{one.Name}: its layers are {thick:0.000} m thick together and the wall only {wide:0.000} m, so not all of them fit.");
    }

    static void CheckElement(RuptureElement mark, List<RuptureFinding> found)
    {
        if (Above<RuptureBuilding>(mark) == null) found.Doubtful(mark, $"{mark.Name}: a RuptureElement says something about one part of a RuptureBuilding, and there is none above it.");
        else if (mark.GetParent() is not MeshInstance3D && !mark.Ignore) found.Doubtful(mark, $"{mark.Name}: put it directly under the MeshInstance3D it is about.");
    }

    static void CheckDecoration(RuptureDecoration worn, List<RuptureFinding> found)
    {
        var parent = worn.GetParent();
        if (Above<RuptureBuilding>(worn) == null && Above<RuptureObject>(worn) == null)
            found.Doubtful(worn, $"{worn.Name}: a RuptureDecoration does something only inside a RuptureBuilding or a RuptureObject.");
        else if (parent is not MeshInstance3D && Under<MeshInstance3D>(parent) == null)
            found.Doubtful(worn, $"{worn.Name}: there is no mesh above it or beside it, so it marks nothing.");
        else if (BuildingParts.MarkOf(parent) is { Ignore: false, Foundation: true })
            found.Wrong(worn, $"{worn.Name}: {parent.Name} is marked both as a foundation and as decoration, so it holds nothing up. Remove one of the two.");
    }
}
