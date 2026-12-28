// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Where many things are, as one number: things at the same places, to the centimetre, in the same order give the same one.</summary>
    sealed class PlaceSum
    {
        const uint Start = 2166136261u, Prime = 16777619u;      // (FNV-1a, a common checksum)

        /// <summary>The number so far.</summary>
        internal uint Value { get; private set; } = Start;

        /// <summary>Adds a count.</summary>
        /// <param name="count">Any whole number.</param>
        internal void Add(int count) => Value = (Value ^ (uint)count) * Prime;

        /// <summary>Adds a place.</summary>
        /// <param name="at">m.</param>
        internal void Add(Vector3 at)
        {
            Add(Mathf.RoundToInt(at.x * 100f));
            Add(Mathf.RoundToInt(at.y * 100f));
            Add(Mathf.RoundToInt(at.z * 100f));
        }
    }
}
