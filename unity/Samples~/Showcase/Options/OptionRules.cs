using Rupture.Baked;

namespace Rupture.Showcase
{
    /// <summary>Which settings do something as the others are, as in Rupture's own Inspector: the panel shows only those.</summary>
    static class OptionRules
    {
        const string StyleOf = "style.";        // before the name of a setting that lies in the style

        static bool OfStyle(string name) => name.StartsWith(StyleOf, System.StringComparison.Ordinal);

        /// <summary>Whether a setting changes anything now.</summary>
        /// <param name="of">What it is a setting of.</param>
        /// <param name="name">Its name; one that lies in another has that one's name before it, and a dot.</param>
        internal static bool Does(object of, string name) => of switch
        {
            BreakableObject one => Object(one, name),
            BakedBuilding one => Building(one, name),
            RuptureField one => Field(one, name),
            RuptureManager one => Limits(one, name),
            RuptureMaterial one => !OfStyle(name) || Style(name.Substring(StyleOf.Length), one.style.pattern),
            MeltableObject one => name != nameof(MeltableObject.glowLight) || one.glow > 0f,
            _ => true,
        };

        static FracturePattern PatternOf(BreakableObject one)
        {
            var style = one.ownStyle ? one.style : one.material ? one.material.style : null;
            return style?.pattern ?? FracturePattern.Voronoi;
        }

        static bool Object(BreakableObject one, string name)
        {
            if (OfStyle(name)) return one.ownStyle && Style(name.Substring(StyleOf.Length), one.style.pattern);
            bool leaves = one.pieceLife > 0f, skinned = one.TryGetComponent<UnityEngine.SkinnedMeshRenderer>(out _);
            return name switch
            {
                nameof(BreakableObject.insideRegion) => one.useInsideRegion,
                nameof(BreakableObject.skinnedCut) => skinned,
                nameof(BreakableObject.followBones) => skinned && one.holdTogether,
                nameof(BreakableObject.breakRegion) => one.useBreakRegion,
                nameof(BreakableObject.ignoreBelow) => one.damageAddsUp,
                nameof(BreakableObject.againPieces) or nameof(BreakableObject.againMinSize) => one.breakAgain > 0,
                nameof(BreakableObject.pieceEnd) or nameof(BreakableObject.lifeFromRest) => leaves,
                nameof(BreakableObject.endTime) => leaves && one.pieceEnd is PieceEnd.Sink or PieceEnd.Shrink,
                nameof(BreakableObject.islandSize) or nameof(BreakableObject.combineIslands) => one.separateIslands,
                nameof(BreakableObject.sheetThickness) or nameof(BreakableObject.shell) => one.closeHoles,
                _ => Cut(one, name, PatternOf(one)),
            };
        }

        static bool Cut(BreakableObject one, string name, FracturePattern pattern) => name switch
        {
            nameof(BreakableObject.pieces) => pattern is not (FracturePattern.Radial or FracturePattern.Custom or FracturePattern.Slices or FracturePattern.Decompose) && !(pattern == FracturePattern.Hexagon && one.ownStyle && one.style.cellSize > 0f),
            nameof(BreakableObject.unevenness) => pattern is FracturePattern.Voronoi or FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Bricks,
            nameof(BreakableObject.focusStrength) or nameof(BreakableObject.focusSize) => Crowds(pattern),
            nameof(BreakableObject.focus) => Crowds(pattern) || pattern == FracturePattern.Radial,
            _ => true,
        };

        static bool Crowds(FracturePattern pattern) => pattern is FracturePattern.Voronoi or FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Thickness or FracturePattern.Bricks;

        static bool Style(string name, FracturePattern pattern) => name switch
        {
            nameof(FractureStyle.axisMode) or nameof(FractureStyle.axis) => pattern is FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Radial or FracturePattern.Slice or FracturePattern.Hexagon,
            nameof(FractureStyle.strength) => pattern is FracturePattern.Splinters or FracturePattern.Slabs,
            nameof(FractureStyle.thinBias) => pattern == FracturePattern.Thickness,
            nameof(FractureStyle.rings) or nameof(FractureStyle.rays) or nameof(FractureStyle.webRadius) or nameof(FractureStyle.randomRings) or nameof(FractureStyle.ringFocus) or nameof(FractureStyle.randomRays) => pattern == FracturePattern.Radial,
            nameof(FractureStyle.clusterAmount) or nameof(FractureStyle.clusterRadius) => pattern == FracturePattern.Custom,
            nameof(FractureStyle.cellSize) or nameof(FractureStyle.offset) or nameof(FractureStyle.jitter) or nameof(FractureStyle.joinBelow) => pattern == FracturePattern.Hexagon,
            _ => true,
        };

        static bool Building(BakedBuilding one, string name) => name switch
        {
            nameof(BakedBuilding.strainTime) or nameof(BakedBuilding.uneven) or nameof(BakedBuilding.bending) => one.strain,
            nameof(BakedBuilding.bendingSafety) => one.strain && one.bending,
            nameof(BakedBuilding.pieceLifeBelow) or nameof(BakedBuilding.lifeFromRest) or nameof(BakedBuilding.pieceEnd) => one.pieceLife > 0f,
            nameof(BakedBuilding.endTime) => one.pieceLife > 0f && one.pieceEnd is PieceEnd.Sink or PieceEnd.Shrink,
            _ => true,
        };

        static bool Field(RuptureField one, string name) => name switch
        {
            nameof(RuptureField.radius) => one.shape != FieldShape.Box,
            nameof(RuptureField.size) => one.shape == FieldShape.Box,
            nameof(RuptureField.height) => one.shape == FieldShape.Column,
            nameof(RuptureField.core) => one.falloff != BlastFalloff.None,
            nameof(RuptureField.noiseSize) or nameof(RuptureField.noiseSpeed) => one.noise > 0f,
            nameof(RuptureField.waveLength) => one.waveSpeed > 0f,
            nameof(RuptureField.shakeRate) => one.shake > 0f,
            _ => true,
        };

        static bool Limits(RuptureManager one, string name) => name switch
        {
            nameof(RuptureManager.behindCamera) or nameof(RuptureManager.behindTime) or nameof(RuptureManager.behindDistance) or nameof(RuptureManager.removeBehind) => one.freezeBehind,
            nameof(RuptureManager.fewestBodies) or nameof(RuptureManager.physicsShare) or nameof(RuptureManager.frameRateToKeep) => one.adaptBodies,
            _ => true,
        };
    }
}
