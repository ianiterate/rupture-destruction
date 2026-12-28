// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>A dent in metal: a bowl with an uneven outline and a crease round it.</summary>
    struct BentDent
    {
        /// <summary>How far its uneven outline goes at the most, of its reach.</summary>
        internal const float Outmost = 1.25f;

        const float Uneven = 0.12f;         // of its reach: how far its outline goes in and out, for each of the two waves in it
        const float Fold = 0.12f;           // of its reach: how round the fold at its edge is

        /// <summary>Its middle, and how far that was pushed in.</summary>
        public Vector3 at, push;

        /// <summary>How far round its middle the surface goes along, m, and a number that makes its outline like no other's.</summary>
        public float reach, turn;

        /// <summary>What <see cref="BentShape.Folds"/> was when it came, or last reached further than before.</summary>
        public int fold;

        /// <summary>How far a point is moved by it.</summary>
        internal readonly Vector3 Moves(Vector3 point)
        {
            Vector3 from = point - at;
            float square = from.sqrMagnitude, most = reach * Outmost;
            return square > most * most ? Vector3.zero : push * Share(from, Mathf.Sqrt(square));
        }

        readonly float Share(Vector3 from, float far)
        {
            float around = far < 1e-5f ? 0f : Mathf.Sin(((from.x + (from.y * 1.7f)) / far * 2.6f) + turn) + Mathf.Sin(((from.z - (from.y * 0.6f)) / far * 4.1f) + (turn * 1.7f));
            float r = far / (reach * (1f + (Uneven * around)));
            if (r >= 1f) return 0f;
            // (Steeper towards its edge than a drop of water would leave: sheet folds there. But no point in its middle, and no knife's edge round it.)
            float deep = 1f - (r * r), side = 1f - r;
            return Mathf.Lerp(deep * deep, side * side * (1f + Fold) / (side + Fold), 0.5f);
        }
    }
}
