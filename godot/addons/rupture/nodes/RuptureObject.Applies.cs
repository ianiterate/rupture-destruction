using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;

namespace Rupture;

// Which of its settings do something as the others are: the inspector shows only those.
public partial class RuptureObject
{
    static readonly Dictionary<string, Func<BreakableObject, bool>> byOther = new()
    {
        [nameof(BreakableObject.insideRegion)] = set => set.useInsideRegion,
        [nameof(BreakableObject.breakRegion)] = set => set.useBreakRegion,
        [nameof(BreakableObject.ignoreBelow)] = set => set.damageAddsUp,
        [nameof(BreakableObject.againPieces)] = set => set.breakAgain > 0,
        [nameof(BreakableObject.againMinSize)] = set => set.breakAgain > 0,
        [nameof(BreakableObject.pieceEnd)] = set => set.pieceLife > 0f,
        [nameof(BreakableObject.lifeFromRest)] = set => set.pieceLife > 0f,
        [nameof(BreakableObject.endTime)] = set => set.pieceLife > 0f && set.pieceEnd is PieceEnd.Sink or PieceEnd.Shrink,
        [nameof(BreakableObject.islandSize)] = set => set.separateIslands,
        [nameof(BreakableObject.combineIslands)] = set => set.separateIslands,
        [nameof(BreakableObject.sheetThickness)] = set => set.closeHoles,
        [nameof(BreakableObject.shell)] = set => set.closeHoles,
        [nameof(BreakableObject.bricksStickOut)] = set => set.looseBricksFall,
    };

    static readonly Dictionary<string, Func<FracturePattern, bool>> byPattern = new()
    {
        [nameof(BreakableObject.unevenness)] = PatternRules.UsesUnevenness,
        [nameof(BreakableObject.focusStrength)] = PatternRules.UsesCrowding,
        [nameof(BreakableObject.focusSize)] = PatternRules.UsesCrowding,
        [nameof(BreakableObject.focus)] = pattern => PatternRules.UsesCrowding(pattern) || pattern == FracturePattern.Radial,
    };

    /// <summary>How it is cut: in a pattern of its own, or in that of what it is made of.</summary>
    internal FractureStyle PatternInUse
    {
        get
        {
            var set = Asks<BreakableObject>();
            return (set.ownStyle ? set.style : (Matter ?? RuptureMatter.Concrete).Named().style) ?? new FractureStyle();
        }
    }

    /// <inheritdoc />
    private protected override bool Applies(string setting, bool within)
    {
        var set = Asks<BreakableObject>();
        var style = PatternInUse;
        if (within) return set.ownStyle && PatternRules.Shows(setting, style.pattern);
        if (setting == nameof(BreakableObject.pieces)) return PatternRules.UsesCount(style.pattern) && !style.SizedByCell;
        if (setting is nameof(BreakableObject.looseBricksFall) or nameof(BreakableObject.bricksStickOut) && !OfBrick(set)) return false;
        if (setting == nameof(BreakableObject.skinnedCut)) return HasSkeleton();
        if (setting == nameof(BreakableObject.followBones)) return set.holdTogether && HasSkeleton();
        if (byOther.TryGetValue(setting, out var other)) return other(set);
        return !byPattern.TryGetValue(setting, out var uses) || uses(style.pattern);
    }

    bool OfBrick(BreakableObject set) => set.holdTogether && (Matter ?? RuptureMatter.Concrete).Named().behaviour == BreakBehaviour.Masonry;

    bool HasSkeleton() => ObjectBody.Of(this) is { HasSkeleton: true };

    /// <inheritdoc />
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsStringName() == PropertyName.Bricks && PatternInUse.pattern != FracturePattern.Bricks) property["usage"] = (int)PropertyUsageFlags.NoEditor;
    }

    /// <summary>What is drawn of its settings in the 3D view is drawn anew.</summary>
    internal void Redraw()
    {
        if (!Godot.Engine.IsEditorHint() || !IsInsideTree()) return;
        UpdateGizmos();
        foreach (var child in GetChildren()) if (child is Marker3D mark) mark.UpdateGizmos();
    }

    private protected override void Changed() => Redraw();
}
