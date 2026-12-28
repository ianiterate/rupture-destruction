// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>How a blast weakens with distance from its centre.</summary>
    public enum BlastFalloff
    {
        /// <summary>Quickly: full at the centre, a quarter at half the radius, nothing at the radius. The default.</summary>
        Quick,
        /// <summary>Evenly: full at the centre, half at half the radius, nothing at the radius.</summary>
        Even,
        /// <summary>Not at all: full everywhere inside the radius.</summary>
        None,
    }
}
