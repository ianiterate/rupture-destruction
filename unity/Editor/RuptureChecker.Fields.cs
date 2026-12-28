using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;

namespace Rupture.Editor
{
    // The checks of fields: one that does nothing, one with no path, and one that asks a building for what it does not do.
    public static partial class RuptureChecker
    {
        static void CheckFields(List<RuptureFinding> found)
        {
            var fields = All<RuptureField>();
            foreach (var one in fields)
            {
                if (one.DoesNothing) found.Doubtful(one, $"{one.name}: every effect of this Rupture Field is at 0, so it does nothing. Give it one under What It Does.");
                if (one.ShakesTooBriefly)
                    found.Doubtful(one, $"{one.name}: its wave has passed in {one.Passes:0.00} s, before the ground has gone to and fro once. Set Wave Length to 0, and Lasts to how long it is to shake.", () => LetItGoOn(one));
                if (one.shape == FieldShape.Path && one.transform.childCount == 0)
                    found.Wrong(one, $"{one.name}: the shape of this Rupture Field is a path, and it has no points. Put an empty object under it for each point, in the order it should go.");
            }

            var asking = System.Array.FindAll(fields, one => one.AsksForLoads);
            if (asking.Length == 0) return;
            foreach (var building in All<BakedBuilding>())
            {
                if (building.strain || !building.structure) continue;
                var by = System.Array.Find(asking, one => one.ReachesEver(building.structure.bounds, building.transform));
                if (!by) continue;
                string what = by.load > 0f ? "loads" : "shakes";
                found.Doubtful(building, $"{building.name}: {by.name} {what} it, and its Strain is off: then a load does nothing to it, and an earthquake only makes it tip over. Turn Strain on.", () => TurnStrainOn(building));
            }
        }

        // (With no length it acts on all that is behind its front, so without an end of its own it would go on for ever.)
        static void LetItGoOn(RuptureField field)
        {
            Undo.RecordObject(field, "Set Wave Length to 0");
            field.waveLength = 0f;
            if (field.lasts <= 0f) field.lasts = FieldKinds.QuakeLasts;
        }

        static void TurnStrainOn(BakedBuilding building)
        {
            Undo.RecordObject(building, "Turn Strain On");
            building.strain = true;
        }
    }
}
