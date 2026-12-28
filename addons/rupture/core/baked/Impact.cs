// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>A blow that a falling part took, or gave: it breaks up there in its turn.</summary>
    readonly struct Impact
    {
        /// <summary>The part.</summary>
        internal readonly BakedBody body;

        /// <summary>Where it struck, world space.</summary>
        internal readonly Vector3 point;

        /// <summary>How it was going there, m/s.</summary>
        internal readonly Vector3 velocity;

        /// <summary>The way it was going before it struck, or towards what struck it, world space, of length 1.</summary>
        internal readonly Vector3 way;

        /// <summary>How hard, m/s.</summary>
        internal readonly float speed;

        /// <summary>The other building it struck, if it did: one it only came down beside is not hurt.</summary>
        internal readonly BakedBuilding onto;

        /// <summary>Initializes a new instance of the <see cref="Impact"/> struct.</summary>
        /// <param name="body">The part.</param>
        /// <param name="point">Where it struck, world space.</param>
        /// <param name="speed">How hard, m/s.</param>
        /// <param name="velocity">How it was going there, m/s.</param>
        /// <param name="way">The way it was going before it struck, of any length.</param>
        /// <param name="onto">The other building it struck, or null.</param>
        internal Impact(BakedBody body, Vector3 point, float speed, Vector3 velocity, Vector3 way, BakedBuilding onto = null)
        {
            this.body = body;
            this.point = point;
            this.speed = speed;
            this.velocity = velocity;
            this.way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.down;
            this.onto = onto;
        }
    }
}
