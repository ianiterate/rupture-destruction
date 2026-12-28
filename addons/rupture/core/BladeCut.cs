// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>One cut by a blade, as handed to what it passes through (see <see cref="IRuptureBladeTarget"/>).</summary>
    public readonly struct BladeCut
    {
        /// <summary>The cutting plane, world space.</summary>
        public Plane Plane { get; }
        /// <summary>Where the blade touched, world space.</summary>
        public Vector3 Point { get; }
        /// <summary>The middle of the slot the blade takes out, world space.</summary>
        public Vector3 Centre { get; }
        /// <summary>Which way the slot is turned.</summary>
        public Quaternion Rotation { get; }
        /// <summary>Half the slot's size along its own axes, m: as thin as the blade's kerf across the plane.</summary>
        public Vector3 HalfExtents { get; }
        /// <summary>True when the blade met it while moving: cut without holding up the frame if you can. False when a cut was asked for from code, to be made at once.</summary>
        public bool Soon { get; }
        /// <summary>The blade's settings: how fast the sides part, how thin a part it leaves alone, its kerf, its blow and its cooldown.</summary>
        public RuptureBlade Blade { get; }

        /// <summary>Initializes a new instance of the <see cref="BladeCut"/> struct.</summary>
        /// <param name="blade">The blade that cuts.</param>
        /// <param name="plane">The cutting plane, world space.</param>
        /// <param name="point">Where the blade touched, world space.</param>
        /// <param name="centre">The middle of the slot, world space.</param>
        /// <param name="rotation">Which way the slot is turned.</param>
        /// <param name="halfExtents">Half the slot's size, m.</param>
        /// <param name="soon">True when the blade met it while moving.</param>
        public BladeCut(RuptureBlade blade, Plane plane, Vector3 point, Vector3 centre, Quaternion rotation, Vector3 halfExtents, bool soon = false)
        {
            Blade = blade; Plane = plane; Point = point; Centre = centre; Rotation = rotation; HalfExtents = halfExtents; Soon = soon;
        }
    }
}
