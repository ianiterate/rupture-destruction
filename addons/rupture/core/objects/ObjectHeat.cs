// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How hot an object is by itself, and what that leaves it of its strength.</summary>
    sealed class ObjectHeat
    {
        readonly BreakableObject target;

        /// <summary>How long it takes to lose two thirds of its heat, s.</summary>
        internal const float CoolsIn = 30f;
        // Degrees over cold when it was last heated, and when that was.
        float warmth, warmedAt;

        /// <summary>Initializes a new instance of the <see cref="ObjectHeat"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectHeat(BreakableObject target)
        {
            this.target = target;
        }

        /// <summary>How hot it is itself, degrees C.</summary>
        internal float Now => warmth <= 0f ? HeatLimits.Cold : HeatLimits.Cold + warmth * Mathf.Exp(-(RuptureWorld.Now - warmedAt) / CoolsIn);

        /// <summary>The share of its strength that leaves it.</summary>
        internal float Strength => warmth <= 0f ? 1f : target.Material.StrengthAt(Now);

        /// <summary>What its toughness is worth now.</summary>
        internal float Toughness => target.toughness * Mathf.Max(0.02f, target.StrengthLeft * target.Weakness.Left);

        /// <summary>
        /// A heat on it for so long. True once it has no strength left and gives way. (It has one temperature: what a small flame
        /// gives a big object is shared out over all of it.)
        /// </summary>
        internal bool Warm(Bounds bounds, Vector3 point, float radius, float temperature, float seconds)
        {
            float far = Mathf.Sqrt(bounds.SqrDistance(point)), covered = Covered(bounds, radius);
            var limits = target.Material.Heat;
            float now = Now;
            warmth = limits.Warmed(now, RuptureHeat.Share(temperature, far, radius), seconds * covered) - HeatLimits.Cold;
            warmedAt = RuptureWorld.Now;
            return now < limits.fails && warmth + HeatLimits.Cold >= limits.fails;
        }

        /// <summary>How much of it a heat takes hold of.</summary>
        internal static float Covered(Bounds bounds, float radius) => Mathf.Clamp01(radius * 2f / Mathf.Max(0.01f, bounds.size.magnitude));

        /// <summary>It is cold again.</summary>
        internal void Forget() => warmth = 0f;
    }
}
