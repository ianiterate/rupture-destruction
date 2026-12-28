// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    /// <summary>Where a piece or an element of a baked building is, when it does not ride a loose part: that is the part's number, from 0.</summary>
    static class PieceState
    {
        /// <summary>A piece that stands with the building.</summary>
        internal const int Standing = -1;

        /// <summary>A piece that is no body of its own any more: crumbled, taken away or merged into the rubble.</summary>
        internal const int Gone = -2;

        /// <summary>An element that stands whole, with the building.</summary>
        internal const int ElementStanding = -1;

        /// <summary>An element in pieces: each goes by its own state.</summary>
        internal const int ElementBroken = -3;
    }
}
