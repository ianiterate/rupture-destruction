using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A light that flares up and is gone.</summary>
    public sealed class Flash : MonoBehaviour
    {
        Light lamp;
        float left, lasts = 1f, strength;

        /// <summary>A small lamp that shines every way.</summary>
        /// <param name="under">What it belongs to.</param>
        /// <param name="colour">Its light.</param>
        /// <param name="reach">How far it is seen, m.</param>
        internal static Light Lamp(Transform under, Color colour, float reach)
        {
            var made = Made.Of<Light>(under, "Light");
            (made.type, made.color, made.range, made.shadows, made.enabled) = (LightType.Point, colour, reach, LightShadows.None, false);
            return made;
        }

        /// <summary>It flares up.</summary>
        /// <param name="at">Where, in the world.</param>
        /// <param name="how">How bright.</param>
        /// <param name="reach">How far it is seen, m.</param>
        /// <param name="seconds">How long.</param>
        internal void At(Vector3 at, float how, float reach, float seconds)
        {
            if (!lamp) lamp = Lamp(transform, new Color(1f, 0.74f, 0.42f), reach);
            transform.position = at;
            (lamp.range, strength, lasts, left) = (reach, how, seconds, seconds);
            Shine();
        }

        void Update()
        {
            if (left <= 0f) return;
            left -= Time.deltaTime;
            Shine();
        }

        void Shine()
        {
            lamp.enabled = left > 0f;
            lamp.intensity = strength * (left / lasts) * (left / lasts);
        }
    }
}
