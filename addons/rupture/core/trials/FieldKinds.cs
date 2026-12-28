// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The ready-made fields of the Rupture menu. All of them wait until they are fired.</summary>
    static class FieldKinds
    {
        /// <summary>A blast wave that goes out from its middle and soon weakens: far off it breaks glass, nearer by brick too, and drives it along.</summary>
        internal static void Shockwave(RuptureField field)
        {
            Begin(field, FieldShape.Ball, 40f);
            (field.falloff, field.waveSpeed, field.waveLength) = (BlastFalloff.Quick, 60f, 6f);
            (field.damage, field.outward, field.lift) = (120f, 300f, 30f);
        }

        /// <summary>How long an earthquake lasts unless it is told otherwise, s.</summary>
        internal const float QuakeLasts = 12f;

        /// <summary>Twelve seconds of strong shaking, far around.</summary>
        internal static void Earthquake(RuptureField field)
        {
            Begin(field, FieldShape.Ball, 200f);
            (field.core, field.lasts) = (0.5f, QuakeLasts);
            (field.shake, field.shakeRate) = (0.35f, 2f);
        }

        /// <summary>A gust that sweeps through a box, the way it faces, and takes along what is loose.</summary>
        internal static void Gust(RuptureField field)
        {
            Begin(field, FieldShape.Box, 10f);
            (field.size, field.falloff) = (new Vector3(12f, 8f, 30f), BlastFalloff.None);
            (field.waveSpeed, field.waveLength, field.noise) = (20f, 15f, 0.5f);
            (field.forward, field.lift) = (18f, 5f);
        }

        /// <summary>A box in which everything loses most of its strength: put it round the foot of a building.</summary>
        internal static void WeakZone(RuptureField field)
        {
            Begin(field, FieldShape.Box, 10f);
            (field.size, field.falloff) = (new Vector3(8f, 3f, 8f), BlastFalloff.None);
            field.weaken = 0.9f;
        }

        /// <summary>Stops everything loose in mid-air for three seconds.</summary>
        internal static void Hold(RuptureField field)
        {
            Begin(field, FieldShape.Ball, 20f);
            field.falloff = BlastFalloff.None;
            (field.hold, field.lasts) = (true, 3f);
        }

        static void Begin(RuptureField field, FieldShape shape, float radius) => (field.shape, field.radius, field.fromStart, field.outward) = (shape, radius, false, 0f);
    }
}
