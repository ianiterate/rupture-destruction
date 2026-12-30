// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The cut a blade made in something, as long as the blade is in it: it does not shave what it leans against as it is moved on. It cuts
    /// again once it was turned or moved aside, or has been out of there for a moment.
    /// </summary>
    sealed class BladeSlot
    {
        const float Leaves = 0.5f;                          // s
        const float Turned = 0.82f, Shifted = 0.2f;         // a cosine, and m

        readonly RuptureBlade blade;
        readonly Plane plane;
        readonly Vector3 at;
        float touched;

        /// <summary>Initializes a new instance of the <see cref="BladeSlot"/> class.</summary>
        /// <param name="cut">The cut.</param>
        internal BladeSlot(in BladeCut cut)
            : this(cut.Blade, cut.Plane, cut.Plane.ClosestPointOnPlane(cut.Centre))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="BladeSlot"/> class, for one of several things in one cut.</summary>
        /// <param name="blade">What cut it.</param>
        /// <param name="plane">Along which plane, in the world.</param>
        /// <param name="at">Where on that plane.</param>
        internal BladeSlot(RuptureBlade blade, Plane plane, Vector3 at)
        {
            this.blade = blade;
            this.plane = plane;
            this.at = at;
            touched = RuptureWorld.Now;
        }

        /// <summary>The same for a part that has just been made.</summary>
        internal BladeSlot Again() => new(blade, plane, at);

        /// <summary>Whether a blade that touches it is still in this cut.</summary>
        /// <param name="cut">What that would cut now.</param>
        internal bool Holds(in BladeCut cut)
        {
            float now = RuptureWorld.Now;
            if (!ReferenceEquals(blade, cut.Blade) || !cut.Soon || now - touched > Leaves) return false;
            touched = now;
            return Mathf.Abs(Vector3.Dot(plane.normal, cut.Plane.normal)) > Turned && Mathf.Abs(cut.Plane.GetDistanceToPoint(at)) < Shifted;
        }
    }
}
