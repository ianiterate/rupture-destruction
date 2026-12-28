// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How a long thing bows and twists along its length, between its two ends, which stay where they are. In numbers alone, so that a job can work with it.</summary>
    struct BentCurve
    {
        /// <summary>The way its longest side runs: 0 along x, 1 along y, 2 along z.</summary>
        public int axis;

        /// <summary>Where it begins along that, and how long it is, m.</summary>
        public float low, length;

        /// <summary>Its middle.</summary>
        public Vector3 centre;

        /// <summary>Whether it bows or twists at all.</summary>
        public bool bows;

        /// <summary>How far it is bent in the middle by what it carries or how hot it is, and at its knee by blows.</summary>
        public Vector3 sag, bow;

        /// <summary>How far each of those twists it, degrees, and where along its length the knee is, 0 to 1.</summary>
        public float sagTwist, twist, knee;

        /// <summary>How much of the sag a point takes part in: 0 at both ends, 1 in the middle.</summary>
        internal readonly float Belly(Vector3 at) => Belly(at, 0.5f);

        readonly float Belly(Vector3 at, float top)
        {
            float t = Mathf.Clamp01((Along(at) - low) / Mathf.Max(1e-5f, length));
            float s = Mathf.Sin((t < top ? t / top : (1f - t) / (1f - top)) * Mathf.PI * 0.5f);
            return s * s;
        }

        readonly float Along(Vector3 at) => axis == 0 ? at.x : axis == 1 ? at.y : at.z;

        /// <summary>Where a point of it has moved to.</summary>
        internal readonly Vector3 Moved(Vector3 at)
        {
            if (!bows) return at;
            float sags = Belly(at), bends = Belly(at, knee);
            return Turned(at, ((sagTwist * sags) + (twist * bends)) * Mathf.Deg2Rad) + (sag * sags) + (bow * bends);
        }

        // Round the line through its middle, along its length.
        readonly Vector3 Turned(Vector3 at, float angle)
        {
            if (angle == 0f) return at;
            Vector3 from = at - centre;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return axis switch
            {
                0 => new Vector3(at.x, centre.y + (from.y * c) - (from.z * s), centre.z + (from.y * s) + (from.z * c)),
                1 => new Vector3(centre.x + (from.z * s) + (from.x * c), at.y, centre.z + (from.z * c) - (from.x * s)),
                _ => new Vector3(centre.x + (from.x * c) - (from.y * s), centre.y + (from.x * s) + (from.y * c), at.z),
            };
        }
    }
}
