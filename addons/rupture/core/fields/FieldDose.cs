// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>What a <see cref="RuptureField"/> does to a place from one look at it to the next.</summary>
    readonly struct FieldDose
    {
        /// <summary>The energy it breaks things with, J for every cubic metre of them.</summary>
        internal readonly float damage;
        /// <summary>The share of its strength that it takes, 0 to 1.</summary>
        internal readonly float weaken;
        /// <summary>How hot it is there, degrees C.</summary>
        internal readonly float temperature;
        /// <summary>For how long, s.</summary>
        internal readonly float seconds;
        /// <summary>How far from the field's middle that is, as its wave goes, m.</summary>
        internal readonly float way;
        /// <summary>Where it comes from, world space.</summary>
        internal readonly Vector3 source;
        /// <summary>How fast something loose gets there by its push in that time, m/s.</summary>
        internal readonly Vector3 push;
        /// <summary>It passes as a wave, and does not stay.</summary>
        internal readonly bool passes;

        /// <summary>Initializes a new instance of the <see cref="FieldDose"/> struct.</summary>
        /// <param name="place">The place, as the field sees it.</param>
        /// <param name="seconds">For how long it acts there, s.</param>
        /// <param name="damage">J/m3.</param>
        /// <param name="weaken">0 to 1.</param>
        /// <param name="temperature">Degrees C.</param>
        /// <param name="push">m/s.</param>
        /// <param name="passes">Whether it is a wave.</param>
        internal FieldDose(in FieldPlace place, float seconds, float damage, float weaken, float temperature, Vector3 push, bool passes)
        {
            (this.push, this.passes) = (push, passes);
            (way, source) = (place.way, place.source);
            (this.seconds, this.damage, this.weaken, this.temperature) = (seconds, damage, weaken, temperature);
        }
    }
}
