// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something heat can weaken: <see cref="RuptureHeat.At"/> and every <see cref="RuptureHeater"/> ask each registered
    /// target whose bounds they reach. Baked buildings, breakable and meltable objects are targets already; a game's own
    /// thing implements this and calls <see cref="RuptureHeat.Register"/> in OnEnable and
    /// <see cref="RuptureHeat.Unregister"/> in OnDisable.
    /// </summary>
    public interface IRuptureHeatTarget
    {
        /// <summary>Where it is, world space: a heat that does not reach these bounds leaves it alone.</summary>
        Bounds WorldBounds { get; }

        /// <summary>It is held in a heat for a moment.</summary>
        /// <param name="point">The middle of the heat, world space.</param>
        /// <param name="radius">How far it reaches, m: full to half way, nothing at the edge (see <see cref="RuptureHeat.Share"/>).</param>
        /// <param name="temperature">How hot it is in the middle, degrees C.</param>
        /// <param name="seconds">For how long.</param>
        void Heated(Vector3 point, float radius, float temperature, float seconds);

        /// <summary>How hot it is nearest to a point, degrees C.</summary>
        /// <param name="point">World space.</param>
        /// <returns>Degrees C.</returns>
        float TemperatureAt(Vector3 point);
    }
}
