// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The colour of a load: green carries no more than it was made for, yellow is halfway from there to its limit, red is at its
    /// limit or over it and gives way.
    /// </summary>
    static class LoadColour
    {
        const float Light = 0.12f, Made = 0.3f, Full = 0.75f;   // how solid it is drawn: with no load, with what it was made for, at its limit

        /// <summary>The colour of what carries no more than it was made for.</summary>
        internal static readonly Color Easy = new(0.25f, 0.9f, 0.4f);
        /// <summary>The colour halfway from there to the limit.</summary>
        internal static readonly Color Near = new(1f, 0.85f, 0.2f);

        /// <summary>The colour of what is over its limit.</summary>
        internal static readonly Color Over = new(1f, 0.2f, 0.15f);
        /// <summary>The colour of a part that was taken away.</summary>
        internal static readonly Color Taken = new(0.1f, 0.1f, 0.12f, 0.9f);
        /// <summary>The colour of a part that nothing holds up any more.</summary>
        internal static readonly Color Falling = new(1f, 0.2f, 0.15f, 0.25f);

        /// <summary>The colour of a strain.</summary>
        /// <param name="strain">What a part carries, as a share of the most it can: 1 is the limit.</param>
        /// <param name="safety">How many times what it was made for it can carry (see <see cref="Baked.BakedBuilding.safety"/>): so a whole building is green, whatever its margin.</param>
        /// <returns>The colour, the more solid the more it carries.</returns>
        internal static Color Of(float strain, float safety)
        {
            float made = 1f / Mathf.Max(1.01f, safety), used = Mathf.Clamp01((strain - made) / (1f - made));
            var c = used < 0.5f ? Color.Lerp(Easy, Near, used * 2f) : Color.Lerp(Near, Over, used * 2f - 1f);
            c.a = strain < made ? Mathf.Lerp(Light, Made, strain / made) : Mathf.Lerp(Made, Full, used);
            return c;
        }
    }
}
