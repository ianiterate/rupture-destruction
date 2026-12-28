// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something a <see cref="RuptureActivator"/> can set off: a thing that a blast can break as well, for the activator
    /// finds its targets among those registered with <see cref="RuptureBlast.Register"/>. Breakable objects and baked
    /// buildings are; a game's own breakable implements this one and has both.
    /// </summary>
    public interface IRuptureActivatorTarget : IRuptureBlastTarget
    {
        /// <summary>An activator's ball reaches it. Free what lies inside the ball.</summary>
        /// <param name="point">The ball's middle, world space.</param>
        /// <param name="radius">The ball's radius, m.</param>
        /// <param name="velocity">What the freed pieces are thrown with.</param>
        /// <param name="energy">The energy it strikes with, J.</param>
        /// <returns>The mass freed, kg.</returns>
        float Reached(Vector3 point, float radius, Vector3 velocity, float energy);
    }
}
