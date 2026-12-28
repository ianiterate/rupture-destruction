// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something a physical projectile can break (a baked building, or a game's own breakable). Asked one
    /// step before contact, so the projectile meets what was freed.
    /// </summary>
    public interface IRuptureTarget
    {
        /// <summary>A body of this radius is about to strike at this point and speed. Returns true if it broke anything.</summary>
        bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius);
    }
}
