// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>What a bullet mark looks like.</summary>
    public enum MarkLook
    {
        /// <summary>As is usual for how the material fails: chipped for concrete, crumbled for brick, a star in glass, splintered for timber, pierced for steel.</summary>
        Usual,
        /// <summary>A shallow crater of chipped stone round a small hole, with dust and a few hairlines (concrete, stone).</summary>
        Chipped,
        /// <summary>A round pit of crumbs (brick, plaster).</summary>
        Crumbled,
        /// <summary>A small hole in a web of cracks (glass).</summary>
        Starred,
        /// <summary>A small hole with torn fibres along the grain (timber).</summary>
        Splintered,
        /// <summary>A clean round hole with a ring of bare metal (steel).</summary>
        Pierced,
        /// <summary>Nothing is left on it.</summary>
        None,
    }
}
