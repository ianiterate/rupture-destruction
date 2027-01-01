namespace Rupture;

// Under which heading each setting stands in the inspector. One that is named nowhere here stands under More.
public partial class RuptureObject
{
    static (string heading, string[] names)[] headings => new (string, string[])[]
    {
        ("Breaking", new[]
        {
            nameof(BreakableObject.pieces), nameof(BreakableObject.holdTogether), nameof(BreakableObject.toughness), nameof(BreakableObject.breakOnCollision), nameof(BreakableObject.brokenBy),
            nameof(BreakableObject.damageAddsUp), nameof(BreakableObject.ignoreBelow), nameof(BreakableObject.openSpeed),
            nameof(BreakableObject.breakAgain), nameof(BreakableObject.againPieces), nameof(BreakableObject.againMinSize),
        }),
        ("Brick", new[] { nameof(BreakableObject.looseBricksFall), nameof(BreakableObject.bricksStickOut) }),
        ("The cut", new[]
        {
            nameof(BreakableObject.cutAhead), nameof(BreakableObject.seed), nameof(BreakableObject.focus), nameof(BreakableObject.focusStrength), nameof(BreakableObject.focusSize),
            nameof(BreakableObject.unevenness), nameof(BreakableObject.crackWidth), nameof(BreakableObject.clusters),
            nameof(BreakableObject.useBreakRegion), nameof(BreakableObject.breakRegion), nameof(BreakableObject.dropInside), nameof(BreakableObject.dropSmallerThan),
        }),
        ("Pattern", new[]
        {
            nameof(BreakableObject.ownStyle), nameof(FractureStyle.pattern), nameof(FractureStyle.axisMode), nameof(FractureStyle.axis), nameof(FractureStyle.strength), nameof(FractureStyle.thinBias),
            nameof(FractureStyle.rings), nameof(FractureStyle.rays), nameof(FractureStyle.webRadius), nameof(FractureStyle.randomRings), nameof(FractureStyle.ringFocus), nameof(FractureStyle.randomRays),
            nameof(FractureStyle.clusterAmount), nameof(FractureStyle.clusterRadius),
            nameof(FractureStyle.cellSize), nameof(FractureStyle.offset), nameof(FractureStyle.jitter), nameof(FractureStyle.joinBelow),
        }),
        ("The mesh", new[]
        {
            nameof(BreakableObject.separateIslands), nameof(BreakableObject.islandSize), nameof(BreakableObject.combineIslands),
            nameof(BreakableObject.closeHoles), nameof(BreakableObject.sheetThickness), nameof(BreakableObject.shell),
        }),
        ("With a skeleton", new[] { nameof(BreakableObject.skinnedCut), nameof(BreakableObject.followBones) }),
        ("Broken faces", new[]
        {
            nameof(BreakableObject.keepSurface), nameof(BreakableObject.insideScale), nameof(BreakableObject.useInsideRegion), nameof(BreakableObject.insideRegion), nameof(BreakableObject.smoothInside),
        }),
        ("Marks of damage", new[] { nameof(BreakableObject.showCracks), nameof(BreakableObject.showDents), nameof(BreakableObject.blowsBreakSteel) }),
        ("Its pieces after", new[] { nameof(BreakableObject.pieceLife), nameof(BreakableObject.lifeFromRest), nameof(BreakableObject.pieceEnd), nameof(BreakableObject.endTime) }),
    };
}
