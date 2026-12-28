using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A fire that stays where it is: Rupture's heat, how it looks and how it sounds.</summary>
    public sealed class Torch : MonoBehaviour
    {
        Fire look;
        Hum roar;

        /// <summary>The heat.</summary>
        internal RuptureHeater Heat { get; private set; }

        /// <summary>Whether it burns.</summary>
        internal bool Burns
        {
            get => Heat.enabled;
            set => (Heat.enabled, look.Burns, roar.Strength) = (value, value, value ? 1f : 0f);
        }

        /// <summary>Puts one there. It does not burn yet.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="at">Where, as seen from it.</param>
        /// <param name="wide">How wide its fire is, m.</param>
        /// <param name="fade">How long its sound takes to come and go, s.</param>
        internal static Torch Put(Transform under, Vector3 at, float wide, float fade = 0.5f)
        {
            var made = Made.Of<Torch>(under, "Torch", at);
            made.Heat = Made.Of<RuptureHeater>(made.transform, "Heat", default, one => one.enabled = false);
            made.look = Fire.Put(made.transform, wide);
            made.roar = Hum.Put(made.transform, "fire", 0.5f, fade);
            return made;
        }
    }
}
