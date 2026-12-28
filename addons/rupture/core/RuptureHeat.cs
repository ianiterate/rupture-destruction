// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    /// <summary>
    /// Heat in one call: <c>RuptureHeat.At(point, radius, temperature, seconds)</c> warms every
    /// <see cref="IRuptureHeatTarget"/> it reaches. What gets hot loses strength as its <see cref="RuptureMaterial"/>
    /// says: a building's columns give way under the load they carry, a <see cref="BreakableObject"/> breaks more easily,
    /// a <see cref="MeltableObject"/> sags and melts. Flames, smoke and how a fire spreads are the game's own.
    /// </summary>
    public static class RuptureHeat
    {
        static readonly Targets<IRuptureHeatTarget> targets = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => targets.Clear();

        /// <summary>Every target registered now.</summary>
        public static IReadOnlyList<IRuptureHeatTarget> Targets => targets.All;

        /// <summary>Make a target known to heat (call it in the target's OnEnable). Registering twice does nothing.</summary>
        /// <param name="target">The target.</param>
        public static void Register(IRuptureHeatTarget target) => targets.Add(target);

        /// <summary>Forget a target (call it in the target's OnDisable).</summary>
        /// <param name="target">The target.</param>
        public static void Unregister(IRuptureHeatTarget target) => targets.Remove(target);

        /// <summary>
        /// Hold everything within reach of a point in a heat for a moment. Call it every physics step for a flame or a
        /// laser of a game's own, or once with some seconds for a flash. (A <see cref="RuptureHeater"/> does it by itself.)
        /// </summary>
        /// <param name="point">The middle, world space.</param>
        /// <param name="radius">How far it reaches, m: full to half way, nothing at the edge.</param>
        /// <param name="temperature">How hot it is, degrees C. A wood fire is about 900, a welding flame 3000.</param>
        /// <param name="seconds">For how long.</param>
        /// <returns>How many targets it reached.</returns>
        public static int At(Vector3 point, float radius, float temperature, float seconds)
        {
            if (radius <= 0f || seconds <= 0f) return 0;
            int reached = 0;
            // (A copy: what gives way may switch targets on or off.)
            using (ListPool<IRuptureHeatTarget>.Get(out var asked))
            {
                asked.AddRange(targets.All);
                foreach (var target in asked)
                {
                    if (Targets<IRuptureHeatTarget>.Gone(target) || target.WorldBounds.SqrDistance(point) >= radius * radius) continue;
                    target.Heated(point, radius, temperature, seconds);
                    reached++;
                }
            }
            return reached;
        }

        /// <summary>How hot a heat is at a distance from its middle, degrees C: all of it to half its reach, then less, cold at the edge.</summary>
        /// <param name="temperature">In the middle, degrees C.</param>
        /// <param name="distance">How far away, m.</param>
        /// <param name="radius">How far the heat reaches, m.</param>
        /// <returns>Degrees C.</returns>
        public static float Share(float temperature, float distance, float radius) =>
            Mathf.Lerp(HeatLimits.Cold, temperature, 2f * (1f - distance / Mathf.Max(1e-4f, radius)));
    }
}
