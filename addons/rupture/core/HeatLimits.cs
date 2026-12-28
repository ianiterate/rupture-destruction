// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What heat does to a material: round numbers for a game, near what the material does in a fire, and warming far
    /// quicker than in one. See <see cref="RuptureMaterial.Heat"/>.
    /// </summary>
    public struct HeatLimits
    {
        /// <summary>The temperature of everything that nothing has warmed, degrees C.</summary>
        public const float Cold = 20f;

        /// <summary>It loses strength from here on, degrees C.</summary>
        public float softens;
        /// <summary>None of its strength is left, degrees C.</summary>
        public float fails;
        /// <summary>It runs like a thick liquid from here on, degrees C.</summary>
        public float melts;
        /// <summary>How long it takes to take on two thirds of the heat it is held in, seconds.</summary>
        public float seconds;

        const float Never = 1e5f;             // degrees C: nothing gets as hot as this

        /// <summary>Whether it melts at all: timber only burns.</summary>
        public readonly bool Melts => melts < Never;

        /// <summary>The usual ones for how a material fails.</summary>
        /// <param name="behaviour">How it fails.</param>
        /// <returns>Its limits.</returns>
        public static HeatLimits UsualFor(BreakBehaviour behaviour) => behaviour switch
        {
            BreakBehaviour.Ductile => new HeatLimits { softens = 400f, fails = 900f, melts = 1400f, seconds = 4f },
            BreakBehaviour.Masonry => new HeatLimits { softens = 500f, fails = 1200f, melts = 1600f, seconds = 25f },
            BreakBehaviour.Glass => new HeatLimits { softens = 500f, fails = 700f, melts = 1000f, seconds = 5f },
            BreakBehaviour.Fibrous => new HeatLimits { softens = 200f, fails = 350f, melts = 10f * Never, seconds = 8f },
            _ => new HeatLimits { softens = 300f, fails = 1000f, melts = 1500f, seconds = 20f },
        };

        /// <summary>The share of the strength that is left at a temperature: 1 cold, 0 where it gives way.</summary>
        /// <param name="temperature">Degrees C.</param>
        /// <returns>0 to 1.</returns>
        public readonly float StrengthAt(float temperature)
        {
            float t = Mathf.Clamp01((temperature - softens) / (fails - softens));
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>The temperature after being held in a heat for a while. Heat never cools: what is hotter stays as it is.</summary>
        /// <param name="now">Its temperature now, degrees C.</param>
        /// <param name="heat">The heat it is held in, degrees C.</param>
        /// <param name="time">For how long, seconds.</param>
        /// <returns>Degrees C.</returns>
        public readonly float Warmed(float now, float heat, float time) => heat <= now ? now : heat - (heat - now) * Mathf.Exp(-time / Mathf.Max(0.01f, seconds));

        /// <summary>The temperature of a cold thing after it was held in a heat for a while, with what it gives off meanwhile.</summary>
        /// <param name="heat">The heat it is held in, degrees C.</param>
        /// <param name="time">For how long, seconds.</param>
        /// <param name="coolTime">How long it takes to lose two thirds of its heat, seconds. Infinite: it loses none.</param>
        /// <returns>Degrees C.</returns>
        public readonly float After(float heat, float time, float coolTime = float.PositiveInfinity)
        {
            float gains = 1f / Mathf.Max(0.01f, seconds), loses = 1f / coolTime;
            return Cold + (Mathf.Max(Cold, heat) - Cold) * gains / (gains + loses) * (1f - Mathf.Exp(-time * (gains + loses)));
        }

        /// <summary>How long a cold thing takes to get to a temperature in a heat, seconds. Infinite if that heat never gets it there.</summary>
        /// <param name="temperature">Degrees C.</param>
        /// <param name="heat">The heat it is held in, degrees C.</param>
        /// <param name="coolTime">How long it takes to lose two thirds of its heat, seconds. Infinite: it loses none.</param>
        /// <returns>Seconds.</returns>
        public readonly float TimeTo(float temperature, float heat, float coolTime = float.PositiveInfinity)
        {
            float gains = 1f / Mathf.Max(0.01f, seconds), loses = 1f / coolTime, most = After(heat, float.PositiveInfinity, coolTime);
            if (temperature <= Cold) return 0f;
            return most <= temperature ? float.PositiveInfinity : -Mathf.Log(1f - (temperature - Cold) / (most - Cold)) / (gains + loses);
        }
    }
}
