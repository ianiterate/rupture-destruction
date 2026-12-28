// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>How a material comes apart, beyond its numbers.</summary>
    public enum BreakBehaviour
    {
        /// <summary>Cracks, then breaks into chunks (concrete, stone).</summary>
        Brittle,
        /// <summary>Comes apart unit by unit along its weaker joints (brick, block).</summary>
        Masonry,
        /// <summary>Shatters into many sharp shards at once.</summary>
        Glass,
        /// <summary>Splinters along the grain (timber).</summary>
        Fibrous,
        /// <summary>Bends and only tears when bent too far (steel).</summary>
        Ductile,
    }
}
