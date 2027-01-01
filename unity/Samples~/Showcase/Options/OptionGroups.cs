using System;
using System.Collections.Generic;
using Rupture.Baked;

namespace Rupture.Showcase
{
    /// <summary>The headings that Rupture's own Inspector puts over the settings of a component, where the component does not carry them itself.</summary>
    static class OptionGroups
    {
        /// <summary>What says how a Breakable Object is cut. It is cut as it comes, so a change of these makes it again.</summary>
        internal const string HowItBreaks = "How it breaks", Surface = "Surface and broken faces", Parts = "Separate parts and open meshes", Clusters = "Clusters and filters";

        static readonly Dictionary<Type, (string heading, string[] names)[]> all = new()
        {
            [typeof(BreakableObject)] = new[]
            {
                ("What it is made of", new[] { nameof(BreakableObject.material), nameof(BreakableObject.toughness), nameof(BreakableObject.breakOnCollision), nameof(BreakableObject.holdTogether), nameof(BreakableObject.skinnedCut), nameof(BreakableObject.followBones) }),
                ("Damage", new[] { nameof(BreakableObject.damageAddsUp), nameof(BreakableObject.ignoreBelow), nameof(BreakableObject.showCracks), nameof(BreakableObject.showDents), nameof(BreakableObject.blowsBreakSteel) }),
                ("Loose pieces", new[] { nameof(BreakableObject.pieceLife), nameof(BreakableObject.lifeFromRest), nameof(BreakableObject.pieceEnd), nameof(BreakableObject.endTime), nameof(BreakableObject.breakAgain), nameof(BreakableObject.againPieces), nameof(BreakableObject.againMinSize) }),
                (HowItBreaks, new[]
                {
                    nameof(BreakableObject.ownStyle), nameof(BreakableObject.style), nameof(BreakableObject.pieces), nameof(BreakableObject.seed), nameof(BreakableObject.unevenness), nameof(BreakableObject.crackWidth), nameof(BreakableObject.openSpeed),
                    nameof(BreakableObject.cutAhead), nameof(BreakableObject.focus), nameof(BreakableObject.focusStrength), nameof(BreakableObject.focusSize),
                }),
                (Surface, new[] { nameof(BreakableObject.keepSurface), nameof(BreakableObject.insideScale), nameof(BreakableObject.useInsideRegion), nameof(BreakableObject.insideRegion), nameof(BreakableObject.smoothInside) }),
                (Parts, new[] { nameof(BreakableObject.separateIslands), nameof(BreakableObject.islandSize), nameof(BreakableObject.combineIslands), nameof(BreakableObject.closeHoles), nameof(BreakableObject.sheetThickness), nameof(BreakableObject.shell) }),
                (Clusters, new[] { nameof(BreakableObject.clusters), nameof(BreakableObject.dropInside), nameof(BreakableObject.dropSmallerThan), nameof(BreakableObject.useBreakRegion), nameof(BreakableObject.breakRegion) }),
            },
            [typeof(BakedBuilding)] = new[]
            {
                ("Carrying its load", new[] { nameof(BakedBuilding.strain), nameof(BakedBuilding.strainTime), nameof(BakedBuilding.uneven), nameof(BakedBuilding.bending), nameof(BakedBuilding.bendingSafety), nameof(BakedBuilding.safety), nameof(BakedBuilding.rubbleCarries), nameof(BakedBuilding.pushShare) }),
                ("Giving way and crumbling", new[] { nameof(BakedBuilding.giveWayTime), nameof(BakedBuilding.raggedBreak), nameof(BakedBuilding.largeToSmall), nameof(BakedBuilding.landingCrackReach), nameof(BakedBuilding.chunkSize), nameof(BakedBuilding.chunkAmount), nameof(BakedBuilding.debrisBelow) }),
                ("Brick", new[] { nameof(BakedBuilding.looseBricksFall), nameof(BakedBuilding.bricksStickOut) }),
                ("Small rubble", new[] { nameof(BakedBuilding.pieceLife), nameof(BakedBuilding.pieceLifeBelow), nameof(BakedBuilding.lifeFromRest), nameof(BakedBuilding.pieceEnd), nameof(BakedBuilding.endTime) }),
                ("Collapse", new[] { nameof(BakedBuilding.collapseBelow), nameof(BakedBuilding.collapseTime), nameof(BakedBuilding.collapseOrder) }),
                ("Tuning", Array.Empty<string>()),
            },
        };

        /// <summary>The heading of a setting and its place among all of them. A setting that is in no list comes last, under the last heading or its own.</summary>
        /// <param name="of">What it is a setting of.</param>
        /// <param name="name">The field's name.</param>
        /// <param name="own">The heading that the component itself puts over it; empty for none.</param>
        internal static (string heading, int place) Of(Type of, string name, string own)
        {
            if (!all.TryGetValue(of, out var groups)) return (own.Length > 0 ? own : "General", 0);
            int place = 0;
            foreach (var (heading, names) in groups)
            {
                int at = Array.IndexOf(names, name);
                if (at >= 0) return (heading, place + at);
                place += names.Length;
            }

            return (groups[^1].heading, place);
        }
    }
}
