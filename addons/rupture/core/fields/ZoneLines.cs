// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Lines in the scene view for the reach of what has one.</summary>
    static class ZoneLines
    {
        const int Corners = 32;     // of a circle

        /// <summary>An upright column on its foot.</summary>
        /// <param name="radius">How wide, m.</param>
        /// <param name="height">How high, m.</param>
        internal static void Column(float radius, float height)
        {
            Vector3 up = Vector3.up * height, right = Vector3.right * radius, forward = Vector3.forward * radius;
            for (int ring = 0; ring < 3; ring++) Circle(up * (ring * 0.5f), right, forward);
            foreach (var side in new[] { right, -right, forward, -forward }) Gizmos.DrawLine(side, side + up);
        }

        /// <summary>A circle.</summary>
        /// <param name="middle">Its middle.</param>
        /// <param name="a">From there to its edge.</param>
        /// <param name="b">The same, a quarter round.</param>
        internal static void Circle(Vector3 middle, Vector3 a, Vector3 b)
        {
            Vector3 last = middle + a;
            for (int i = 1; i <= Corners; i++)
            {
                float turned = i * Mathf.PI * 2f / Corners;
                Vector3 next = middle + a * Mathf.Cos(turned) + b * Mathf.Sin(turned);
                Gizmos.DrawLine(last, next);
                last = next;
            }
        }
    }
}
