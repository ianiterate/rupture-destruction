using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Points and ways of a place in the hall.</summary>
    static class Poses
    {
        /// <summary>A point of the place, in the hall.</summary>
        /// <param name="place">The place.</param>
        /// <param name="point">The point, as seen from it.</param>
        internal static Vector3 At(this Pose place, Vector3 point) => place.position + place.rotation * point;

        /// <summary>The other way round.</summary>
        internal static Vector3 In(this Pose place, Vector3 point) => Quaternion.Inverse(place.rotation) * (point - place.position);
    }
}
