using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <content>The checks of zones: one that does nothing, one with no path, and one that asks a building for what it does not do.</content>
public static partial class RuptureChecker
{
    static void CheckZone(RuptureZone zone, List<RuptureFinding> found)
    {
        var field = zone.Asks<RuptureField>();
        if (field.DoesNothing) found.Doubtful(zone, $"{zone.Name}: every effect of this zone is at 0, so it does nothing. Give it one under What It Does.");
        if (field.ShakesTooBriefly)
            found.Doubtful(zone, $"{zone.Name}: its wave has passed in {field.Passes:0.00} s, before the ground has gone to and fro once. Set Wave Length to 0, and Lasts to how long it is to shake.", fixes => LetItGoOn(zone, field, fixes));
        if (field.shape == FieldShape.Path && zone.PathPoints == 0)
            found.Wrong(zone, $"{zone.Name}: its shape is a path, and it has no points. Put a Node3D under it for each point, in the order it should go.");
    }

    // (With no length it acts on all that is behind its front, so without an end of its own it would go on for ever.)
    static void LetItGoOn(RuptureZone zone, RuptureField field, IFixes fixes)
    {
        fixes.Set(zone, Settings.NameOf(nameof(RuptureField.waveLength)), 0f);
        if (field.lasts <= 0f) fixes.Set(zone, Settings.NameOf(nameof(RuptureField.lasts)), Editor.FieldKinds.QuakeLasts);
    }

    // The buildings that a zone loads or shakes, and that do not follow their loads.
    static void CheckAsked(List<Node> all, List<RuptureFinding> found)
    {
        var asking = all.FindAll(one => one is RuptureZone zone && zone.Asks<RuptureField>().AsksForLoads);
        if (asking.Count == 0) return;
        foreach (var one in all)
        {
            if (one is not RuptureBuilding building || building.Asks<Baked.BakedBuilding>().strain || asking.Find(zone => ((RuptureZone)zone).ReachesEver(building)) is not { } by) continue;
            string what = ((RuptureZone)by).Asks<RuptureField>().load > 0f ? "loads" : "shakes";
            found.Doubtful(building, $"{building.Name}: {by.Name} {what} it, and its Strain is off: then a load does nothing to it, and an earthquake only makes it tip over. Turn Strain on.", fixes => fixes.Set(building, Settings.NameOf(nameof(Baked.BakedBuilding.strain)), true));
        }
    }
}
