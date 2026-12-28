// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>A place in the zone of a <see cref="RuptureField"/>, as the field sees it.</summary>
    readonly struct FieldPlace
    {
        /// <summary>How far it is from the middle: 0 there, 1 at the edge.</summary>
        internal readonly float off;
        /// <summary>How far a wave has come when it gets there, m.</summary>
        internal readonly float way;
        /// <summary>Where what the field does there comes from, world space: cover stands between the two.</summary>
        internal readonly Vector3 source;
        /// <summary>Away from the middle, of length 1.</summary>
        internal readonly Vector3 outward;
        /// <summary>The way the field faces there, of length 1.</summary>
        internal readonly Vector3 along;
        /// <summary>Round the field's axis, of length 1. Zero on the axis itself.</summary>
        internal readonly Vector3 round;

        /// <summary>Initializes a new instance of the <see cref="FieldPlace"/> struct.</summary>
        /// <param name="off">How far it is from the middle, 0 to 1.</param>
        /// <param name="way">How far a wave has come there, m.</param>
        /// <param name="source">Where what the field does there comes from.</param>
        /// <param name="outward">Away from the middle.</param>
        /// <param name="along">The way the field faces there.</param>
        /// <param name="round">Round the field's axis.</param>
        internal FieldPlace(float off, float way, Vector3 source, Vector3 outward, Vector3 along, Vector3 round) =>
            (this.off, this.way, this.source, this.outward, this.along, this.round) = (off, way, source, outward, along, round);
    }
}
