// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>Which settings of a break do something in which pattern, so that an inspector shows only those.</summary>
    static class PatternRules
    {
        /// <summary>Whether a pattern reads a field of its style.</summary>
        /// <param name="field">The field's name.</param>
        /// <param name="type">The pattern.</param>
        /// <returns>True when the field changes how that pattern cuts.</returns>
        internal static bool Shows(string field, FracturePattern type)
        {
            switch (field)
            {
                case nameof(FractureStyle.axisMode):
                case nameof(FractureStyle.axis):
                    return type is FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Radial or FracturePattern.Slice or FracturePattern.Hexagon;
                case nameof(FractureStyle.strength):
                    return type is FracturePattern.Splinters or FracturePattern.Slabs;
                case nameof(FractureStyle.thinBias):
                    return type == FracturePattern.Thickness;
                case nameof(FractureStyle.rings):
                case nameof(FractureStyle.rays):
                case nameof(FractureStyle.webRadius):
                case nameof(FractureStyle.randomRings):
                case nameof(FractureStyle.ringFocus):
                case nameof(FractureStyle.randomRays):
                    return type == FracturePattern.Radial;
                case nameof(FractureStyle.clusterAmount):
                case nameof(FractureStyle.clusterRadius):
                    return type == FracturePattern.Custom;
                case nameof(FractureStyle.cellSize):
                case nameof(FractureStyle.offset):
                case nameof(FractureStyle.jitter):
                case nameof(FractureStyle.joinBelow):
                    return type == FracturePattern.Hexagon;
                default:
                    return true;
            }
        }

        /// <summary>Whether a pattern cuts into the number of pieces asked for (the others place their own cuts).</summary>
        /// <param name="type">The pattern.</param>
        /// <returns>False for Radial, Custom, Slices and Decompose.</returns>
        internal static bool UsesCount(FracturePattern type) =>
            type is not (FracturePattern.Radial or FracturePattern.Custom or FracturePattern.Slices or FracturePattern.Decompose);

        /// <summary>Whether a pattern crowds its pieces round a point.</summary>
        /// <param name="type">The pattern.</param>
        /// <returns>True for Voronoi, Splinters, Slabs, Thickness and Bricks.</returns>
        internal static bool UsesCrowding(FracturePattern type) =>
            type is FracturePattern.Voronoi or FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Thickness or FracturePattern.Bricks;

        /// <summary>Whether a pattern mixes small pieces among big ones when asked to be uneven.</summary>
        /// <param name="type">The pattern.</param>
        /// <returns>True for Voronoi, Splinters, Slabs and Bricks.</returns>
        internal static bool UsesUnevenness(FracturePattern type) =>
            type is FracturePattern.Voronoi or FracturePattern.Splinters or FracturePattern.Slabs or FracturePattern.Bricks;
    }
}
