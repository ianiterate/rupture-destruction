using Rupture.Baked;

namespace Rupture;

// Under which heading each setting stands in the inspector, and which do something as the others are. One that is named nowhere here stands under More.
public partial class RuptureBuilding
{
    static (string heading, string[] names)[] headings => new (string, string[])[]
    {
        ("Carrying its load", new[]
        {
            nameof(BakedBuilding.strain), nameof(BakedBuilding.strainTime), nameof(BakedBuilding.uneven), nameof(BakedBuilding.bending), nameof(BakedBuilding.bendingSafety),
            nameof(BakedBuilding.safety), nameof(BakedBuilding.rubbleCarries), nameof(BakedBuilding.tippingMargin), nameof(BakedBuilding.levelHeight), nameof(BakedBuilding.pushShare),
        }),
        ("Giving way and crumbling", new[]
        {
            nameof(BakedBuilding.giveWayTime), nameof(BakedBuilding.raggedBreak), nameof(BakedBuilding.chunkSize), nameof(BakedBuilding.chunkAmount), nameof(BakedBuilding.crunch),
            nameof(BakedBuilding.debrisBelow), nameof(BakedBuilding.debrisPerBreak), nameof(BakedBuilding.debrisMost), nameof(BakedBuilding.bodiesPerBreak),
            nameof(BakedBuilding.collapseBelow), nameof(BakedBuilding.collapseTime), nameof(BakedBuilding.collapseOrder),
        }),
        ("Struck", new[]
        {
            nameof(BakedBuilding.minStrikeSpeed), nameof(BakedBuilding.maxStrikeReach), nameof(BakedBuilding.strikeCarry), nameof(BakedBuilding.strikeCarryCost), nameof(BakedBuilding.strikeEnergyCost),
            nameof(BakedBuilding.strikeLift), nameof(BakedBuilding.strikeSpread), nameof(BakedBuilding.bluntAbove), nameof(BakedBuilding.bluntReach), nameof(BakedBuilding.bluntMinSpeed), nameof(BakedBuilding.bluntEnergyCost),
        }),
        ("Falling and landing", new[]
        {
            nameof(BakedBuilding.breakSpeed), nameof(BakedBuilding.breakReach), nameof(BakedBuilding.splitAbove), nameof(BakedBuilding.crushAbove), nameof(BakedBuilding.crushDepth), nameof(BakedBuilding.crushedBelow),
            nameof(BakedBuilding.largeToSmall), nameof(BakedBuilding.landingCrackReach), nameof(BakedBuilding.boxesApart), nameof(BakedBuilding.shatterReach), nameof(BakedBuilding.shedAbove), nameof(BakedBuilding.shedRate), nameof(BakedBuilding.shedFor),
            nameof(BakedBuilding.snapAbove), nameof(BakedBuilding.snapTipSpeed), nameof(BakedBuilding.snapEvery), nameof(BakedBuilding.toppleTilt), nameof(BakedBuilding.toppleTurn), nameof(BakedBuilding.toppleLanding),
            nameof(BakedBuilding.proppedAbove), nameof(BakedBuilding.burstAtRest), nameof(BakedBuilding.impactsPerStep),
        }),
        ("Brick", new[] { nameof(BakedBuilding.looseBricksFall), nameof(BakedBuilding.bricksStickOut) }),
        ("Settling", new[]
        {
            nameof(BakedBuilding.freezeAfterLife), nameof(BakedBuilding.freezeAfterStill), nameof(BakedBuilding.stillSpeed),
            nameof(BakedBuilding.mergeSettledAfter), nameof(BakedBuilding.mergeBatch), nameof(BakedBuilding.mergeBelowMass), nameof(BakedBuilding.rubbleBreaks),
        }),
        ("Marks of damage", new[] { nameof(BakedBuilding.showCracks), nameof(BakedBuilding.showDents) }),
        ("Small rubble", new[]
        {
            nameof(BakedBuilding.pieceLife), nameof(BakedBuilding.pieceLifeBelow), nameof(BakedBuilding.lifeFromRest), nameof(BakedBuilding.pieceEnd), nameof(BakedBuilding.endTime),
        }),
        ("Heat", new[] { nameof(BakedBuilding.coolTime), nameof(BakedBuilding.heatGlow) }),
        ("Drawing", new[] { nameof(BakedBuilding.mergeDraws), nameof(BakedBuilding.shadows), nameof(BakedBuilding.pieceShadowDistance), nameof(BakedBuilding.pieceShadowMass) }),
    };

    /// <inheritdoc />
    private protected override bool Applies(string setting, bool within)
    {
        var set = Asks<BakedBuilding>();
        bool leaves = set.pieceLife > 0f;
        return setting switch
        {
            nameof(BakedBuilding.strainTime) or nameof(BakedBuilding.uneven) or nameof(BakedBuilding.bending) => set.strain,
            nameof(BakedBuilding.bendingSafety) => set.strain && set.bending,
            nameof(BakedBuilding.pieceLifeBelow) or nameof(BakedBuilding.lifeFromRest) or nameof(BakedBuilding.pieceEnd) => leaves,
            nameof(BakedBuilding.endTime) => leaves && set.pieceEnd is PieceEnd.Sink or PieceEnd.Shrink,
            nameof(BakedBuilding.bricksStickOut) => set.looseBricksFall,
            _ => true,
        };
    }
}
