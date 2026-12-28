// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>How pieces come loose.</summary>
    struct Loosening
    {
        /// <summary>How fast what gives way under a load goes down at first, m/s.</summary>
        internal static readonly Vector3 GivesWay = Vector3.down * 1.5f;

        /// <summary>What they take over, m/s.</summary>
        internal Vector3 velocity;

        /// <summary>What each of them has of its own on top of that, by its number, m/s. Null: nothing.</summary>
        internal Vector3[] each;

        /// <summary>How fast they go away from the point as well, m/s.</summary>
        internal float outward;

        /// <summary>They go away from the point by their own speed, and not by <see cref="outward"/>.</summary>
        internal bool scattered;

        /// <summary>They are taken away: nothing flies off.</summary>
        internal bool remove;

        /// <summary>None of them gets a body.</summary>
        internal bool allDebris;

        /// <summary>They are ground small: only the heavy ones (<see cref="BakedBuilding.crushedBelow"/>) get a body.</summary>
        internal bool crushed;

        /// <summary>How many go in the same break, when these are only the share of it that is due now.</summary>
        internal int together;

        /// <summary>The body that struck them, if one did: they pass through it at first.</summary>
        internal Rigidbody striker;

        /// <summary>The most speed debris of this blow may have, m/s. 0: nothing struck.</summary>
        internal float fastest;

        /// <summary>The cone they go in, degrees (see <see cref="BakedBuilding.strikeSpread"/>).</summary>
        internal float spread;

        /// <summary>They give way under what stands on them, and are squeezed out.</summary>
        internal static Loosening Overloaded => Crushed(GivesWay);

        /// <summary>As a saw leaves them: they drop as rubble.</summary>
        internal static Loosening Sawn => new() { velocity = Vector3.down, outward = 0.4f, allDebris = true };

        /// <summary>A blow or a landing: they take a velocity over, and scatter a little.</summary>
        /// <param name="velocity">That velocity, m/s.</param>
        /// <returns>How they come loose.</returns>
        internal static Loosening Struck(Vector3 velocity) => new() { velocity = velocity, scattered = true };

        /// <summary>They give way under what lies on them, and are squeezed out.</summary>
        /// <param name="velocity">What they take over, m/s.</param>
        /// <returns>How they come loose.</returns>
        internal static Loosening Crushed(Vector3 velocity) => new() { velocity = velocity, outward = 1.2f, crushed = true };
    }
}
