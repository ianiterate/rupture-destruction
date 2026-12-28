// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>Whether a plan fits the frame (see <see cref="ImpactReport"/>).</summary>
    public enum ImpactVerdict
    {
        /// <summary>Nothing to see: even the slowest frame stays inside the target.</summary>
        Smooth,
        /// <summary>It keeps the target, with one or two frames over it: a hitch some players notice.</summary>
        Fits,
        /// <summary>The average frame keeps the target, but one in a hundred does not: it stutters while they fall.</summary>
        Stutters,
        /// <summary>The average frame misses the target.</summary>
        TooHeavy,
    }
}
