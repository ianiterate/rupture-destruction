using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>
/// Put it under a mesh, or under a node that holds many, to mark them as decoration: roof tiles, icing, a gutter, a sign.
/// Decoration is drawn and nothing else: it has no weight and holds nothing, so what it sits on stands and falls as it would
/// without it. Each piece takes its own share along when it breaks off. For the parts of a RuptureBuilding (bake again after a
/// change) and of a RuptureObject.
/// </summary>
[Tool]
[GlobalClass]
public partial class RuptureDecoration : Node, IPlayed
{
    /// <inheritdoc />
    string IPlayed.Doing => null;

    /// <inheritdoc />
    IReadOnlyList<PlayButton> IPlayed.Buttons => [];

    /// <summary>What hangs together and is no longer than this goes whole with the piece nearest to it, m: a tile, a sweet. What is longer (a gutter, a line of icing) is divided where the pieces are.</summary>
    [Export(PropertyHint.Range, "0,10,0.01,or_greater")] public float WholeBelow { get; set; } = 0.5f;

    /// <summary>What marks a node itself as decoration; null if nothing does.</summary>
    internal static RuptureDecoration On(Node one)
    {
        foreach (var child in one.GetChildren()) if (child is RuptureDecoration mark) return mark;
        return null;
    }

    /// <inheritdoc />
    public override string[] _GetConfigurationWarnings() => RuptureChecker.About(this);
}
