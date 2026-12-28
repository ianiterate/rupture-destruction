using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>How a bay is looked at: the camera circles a point of it.</summary>
    readonly struct View
    {
        /// <summary>That point, in the bay.</summary>
        internal readonly Vector3 At;

        /// <summary>The camera's angle round it, degrees: 0 from the aisle, positive from the right.</summary>
        internal readonly float Yaw;

        /// <summary>Its angle over it, degrees; below 0 it looks up.</summary>
        internal readonly float Pitch;

        /// <summary>How far off it is, m.</summary>
        internal readonly float Distance;

        /// <summary>Initializes a new instance of the <see cref="View"/> struct.</summary>
        internal View(Vector3 at, float yaw, float pitch, float distance) => (At, Yaw, Pitch, Distance) = (at, yaw, pitch, distance);

        /// <summary>Where the camera is, in the bay.</summary>
        internal Vector3 Eye
        {
            get
            {
                float turn = Yaw * Mathf.Deg2Rad, tilt = Pitch * Mathf.Deg2Rad;
                return At + new Vector3(Mathf.Sin(turn) * Mathf.Cos(tilt), Mathf.Sin(tilt), -Mathf.Cos(turn) * Mathf.Cos(tilt)) * Distance;
            }
        }

        /// <summary>The same with another point.</summary>
        internal View To(Vector3 at) => new(at, Yaw, Pitch, Distance);

        /// <summary>The same from another side.</summary>
        internal View From(float yaw, float pitch) => new(At, yaw, pitch, Distance);

        /// <summary>The same from nearer or farther.</summary>
        internal View Off(float distance) => new(At, Yaw, Pitch, distance);

        /// <summary>Between two of them.</summary>
        internal static View Between(View a, View b, float share)
            => new(Vector3.Lerp(a.At, b.At, share), Mathf.Lerp(a.Yaw, b.Yaw, share), Mathf.Lerp(a.Pitch, b.Pitch, share), Mathf.Lerp(a.Distance, b.Distance, share));
    }
}
