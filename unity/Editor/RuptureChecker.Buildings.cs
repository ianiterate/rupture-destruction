using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    // The checks of the buildings, as they stand in the scene and as they are baked.
    public static partial class RuptureChecker
    {
        static void CheckBuilding(BreakableBuilding building, List<RuptureFinding> found)
        {
            BreakableBuildingBaker.Gather(building, out var elements, out var joints, out var from, false);
            if (elements.Count == 0)
            {
                found.Wrong(building, $"{building.name}: a Breakable Building needs children with meshes: they are its pieces.");
                return;
            }

            bool current = building.baked && BreakableBuildingBaker.Fingerprint(building, from) == building.bakedFingerprint;
            CheckStanding(building, joints, from, current, found);
            if (!building.baked || !building.TryGetComponent<BakedBuilding>(out var player) || player.structure != building.baked)
                found.Wrong(building, $"{building.name}: it is not baked, so it does not break. Press Bake.", () => AddedByHand.Bake(building));
            else if (!current)
                found.Doubtful(building, $"{building.name}: its pieces changed since it was baked, so it breaks as it was before. Press Bake.", () => AddedByHand.Bake(building));
            foreach (var go in from)
            {
                if (!go || !IsStatic(go)) continue;
                found.Doubtful(go, $"{building.name}: its piece {go.name} is marked Batching Static, and so may others. The building draws its own pieces: untick Static on them.");
                break;
            }
        }

        static void CheckStanding(BreakableBuilding building, List<BakeJoint> joints, List<GameObject> from, bool current, List<RuptureFinding> found)
        {
            var joined = new HashSet<int>();
            bool grounded = false;
            foreach (var joint in joints)
            {
                joined.Add(joint.a);
                if (joint.b >= 0) joined.Add(joint.b);
                else grounded = true;
            }

            if (!grounded)
                found.Wrong(building, $"{building.name}: none of its pieces stands on the ground, so all of it falls as the game starts. Lower it onto the ground, raise Ground Height, or mark its base as Foundation.");
            // (Baked as it stands, what floats is named from the bake itself: see CheckBaked.)
            if (current) return;
            var loose = from.Where((_, i) => !joined.Contains(i)).ToList();
            if (loose.Count > 0)
                found.Doubtful(loose[0], $"{building.name}: {loose.Count} of its pieces touch nothing and will fall as the game starts (the first is selected by this line). Move them into contact or raise Contact Gap.");
        }

        static void CheckBaked(List<RuptureFinding> found)
        {
            foreach (var one in All<BakedBuilding>())
            {
                if (!one.structure)
                {
                    found.Wrong(one, $"{one.name}: its Baked Building has no baked structure. Bake it from its Breakable Building.");
                    continue;
                }

                if (one.largeToSmall && !one.structure.KnowsStoreys)
                {
                    const string Says = "Large To Small is on, but it was baked before a bake found its storeys and rooms, so it breaks as if that were off.";
                    if (one.TryGetComponent<BreakableBuilding>(out var parts)) found.Doubtful(one, $"{one.name}: {Says} Press Bake.", () => AddedByHand.Bake(parts));
                    else found.Doubtful(one, $"{one.name}: {Says} Bake it again.");
                }

                if (one.rubbleBreaks && !one.structure.HasSmallerPieces && one.TryGetComponent<BreakableBuilding>(out var from))
                    found.Doubtful(one, $"{one.name}: Rubble Breaks is on, but it was baked with that off, so a loose piece that is struck goes to crumbs at once and not into smaller pieces first. Press Bake.", () => AddedByHand.Bake(from));

                if (one.looseBricksFall && BrickSpans.Describe(one.structure) is { } spans) found.Doubtful(one, $"{one.name}: {spans}");

                if (one.mergeDraws)
                    foreach (string line in UnmergedParts.Of(one.structure).ToMend()) found.Doubtful(one, $"{one.name}: {line}");
                var floating = FloatingParts.Find(one.structure);
                if (floating.Count > 0) found.Doubtful(one, $"{one.name}: {FloatingParts.Describe(one.structure, floating)}");
            }
        }
    }
}
