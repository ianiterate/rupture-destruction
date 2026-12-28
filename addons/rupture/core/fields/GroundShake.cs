// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How the ground goes in an earthquake: a few swings of different rates on top of each other, hardest along one way. The same
    /// every time, so that the same earthquake brings the same down.
    /// </summary>
    static class GroundShake
    {
        const float Hardest = 1.34f;            // what all of the swings below come to together, at their worst

        // How often each swings, as a share of the rate, how hard, and where in its swing it begins, in radians.
        static readonly Vector3[] along = { new(1f, 0.62f, 0f), new(1.62f, 0.34f, 1.3f), new(0.47f, 0.27f, 2.1f) };
        static readonly Vector3[] across = { new(0.87f, 0.40f, 0.6f), new(1.41f, 0.24f, 2.9f), new(0.55f, 0.20f, 4f) };

        /// <summary>How it goes at a time: x across and y along the way it is hardest. No longer than 1.</summary>
        /// <param name="time">Since it began, s.</param>
        /// <param name="rate">Shakes a second.</param>
        internal static Vector2 At(float time, float rate) => new Vector2(Sum(across, time * rate), Sum(along, time * rate)) / Hardest;

        static float Sum(Vector3[] swings, float turns)
        {
            float sum = 0f;
            foreach (var swing in swings) sum += swing.y * Mathf.Sin(turns * swing.x * 2f * Mathf.PI + swing.z);
            return sum;
        }
    }
}
