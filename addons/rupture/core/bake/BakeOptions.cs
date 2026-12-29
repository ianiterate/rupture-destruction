// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>How a building is pre-cut.</summary>
    public class BakeOptions
    {
        /// <summary>Pieces are made about this heavy, kg: small cells (bricks) are glued into toothed lumps of it.</summary>
        public float pieceMass = 220f;
        /// <summary>Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh.</summary>
        public float sectionHeight = 9f;
        /// <summary>A piece that fills this much of its bounding box collides as that box; the rest as a hull of at most 16 corners.</summary>
        public float boxFill = 0.7f;
        /// <summary>The most pieces one element is cut into, however heavy it is.</summary>
        public int maxPieces = 48;
        /// <summary>A pane is cut into at least this many parts, however light it is, so that a shot can take out part of it. 0: by its weight, as anything else.</summary>
        public int glassPieces;
        /// <summary>A storey without walls, or a large hall, is divided into bays about this long and wide, m: the "rooms" it breaks into when a building breaks from large to small (<see cref="Rupture.Baked.BakedBuilding.largeToSmall"/>).</summary>
        public float roomSize = 5f;
        /// <summary>How far the cut faces of a piece are pushed about to look broken rather than sliced, m (0: flat cuts).</summary>
        public float roughness = 0.035f;
        /// <summary>The size of the bumps on a roughened face, m.</summary>
        public float roughGrain = 0.22f;
        /// <summary>How many smaller pieces a loose piece breaks into when it is struck again, at most (see <see cref="Baked.BakedBuilding.rubbleBreaks"/>). They are cut with the rest: a light piece into fewer, glass and steel into none. 0: a loose piece that is struck goes to crumbs.</summary>
        public int smallerPieces;
    }
}
