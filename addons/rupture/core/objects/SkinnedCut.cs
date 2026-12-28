// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>When a <see cref="BreakableObject"/> on a skinned (animated) mesh is cut into its pieces.</summary>
    public enum SkinnedCut
    {
        /// <summary>
        /// Cut ahead in its rest pose (in the background, or saved with Save Cut). When it breaks, each piece is
        /// put where its bone is at that moment and thrown with the bone's own motion: no pause, however the
        /// animation plays.
        /// </summary>
        Ahead,
        /// <summary>
        /// Cut at the moment of the blow, in the exact pose it holds: the pieces match the bent mesh to the
        /// vertex, but the blow waits for the cut.
        /// </summary>
        InPose,
    }
}
