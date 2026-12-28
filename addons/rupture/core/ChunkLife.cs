// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>How long a chunk of visual debris stays, and how it goes. As it is without values, it stays.</summary>
    readonly struct ChunkLife
    {
        /// <summary>s; 0: it stays.</summary>
        internal readonly float life;
        /// <summary>Whether that is counted from when it lies still.</summary>
        internal readonly bool fromRest;
        /// <summary>How it goes.</summary>
        internal readonly PieceEnd end;
        /// <summary>How long that takes, s.</summary>
        internal readonly float takes;

        /// <summary>Initializes a new instance of the <see cref="ChunkLife"/> struct.</summary>
        internal ChunkLife(float life, bool fromRest, PieceEnd end, float takes)
        {
            this.life = life; this.fromRest = fromRest; this.end = end; this.takes = takes;
        }
    }
}
