// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>How a loose piece leaves the game when its life is over.</summary>
    public enum PieceEnd
    {
        /// <summary>It is removed at once.</summary>
        Remove,
        /// <summary>It sinks into the ground, then is removed.</summary>
        Sink,
        /// <summary>It shrinks to nothing, then is removed.</summary>
        Shrink,
        /// <summary>It stays where it lies as scenery: still drawn and solid, no longer simulated.</summary>
        Freeze,
    }
}
