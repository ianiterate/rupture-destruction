// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How strong something is on its way from its middle to its edge, and from one patch to the next.</summary>
    static class FieldFade
    {
        /// <summary>What is left of a strength.</summary>
        /// <param name="strength">All of it.</param>
        /// <param name="closeness">1 in the middle, 0 at the edge.</param>
        /// <param name="how">How it weakens on the way.</param>
        internal static float Weakened(float strength, float closeness, BlastFalloff how) => how switch
        {
            BlastFalloff.None => closeness > 0f ? strength : 0f,
            BlastFalloff.Even => strength * closeness,
            _ => strength * closeness * closeness,
        };

        /// <summary>How close to the middle a place counts, with a core in which all is as in the middle.</summary>
        /// <param name="off">0 in the middle, 1 at the edge.</param>
        /// <param name="core">How far the core reaches, of the way to the edge, 0 to 1.</param>
        /// <returns>1 in the core, 0 at the edge.</returns>
        internal static float Closeness(float off, float core) => off <= core ? 1f : Mathf.Clamp01((1f - off) / Mathf.Max(1e-4f, 1f - core));

        /// <summary>How much stronger or weaker something is in one patch than in the next: from about 0 to 2 times, 1 on average.</summary>
        /// <param name="p">The place, in patches.</param>
        /// <param name="time">How far the patches have moved, in patches.</param>
        /// <param name="uneven">How much they differ, 0 to 1.</param>
        internal static float Patch(Vector3 p, float time, float uneven) =>
            1f - uneven + uneven * 2f * Mathf.PerlinNoise(p.x + time, p.z + p.y * 0.37f - time * 0.5f);
    }
}
