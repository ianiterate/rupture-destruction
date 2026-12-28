// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something an explosion can break: <see cref="RuptureBlast.At(Vector3, float)"/> asks every registered target whose
    /// bounds it reaches. Baked buildings and breakable objects are targets already; a game's own breakable
    /// implements this and calls <see cref="RuptureBlast.Register"/> in OnEnable and
    /// <see cref="RuptureBlast.Unregister"/> in OnDisable.
    /// </summary>
    public interface IRuptureBlastTarget
    {
        /// <summary>Where it is, world space: a blast that does not reach these bounds leaves it alone.</summary>
        Bounds WorldBounds { get; }

        /// <summary>
        /// A blast of <paramref name="energy"/> joules at <paramref name="point"/>, reaching
        /// <paramref name="radius"/> metres. Frees what it reaches and returns the mass freed, kg. Bodies it
        /// frees that the blast should throw outward go in <paramref name="thrown"/>; a target that throws
        /// its own pieces leaves them out. It does not report the explosion: the blast does that once.
        /// </summary>
        /// <param name="point">The centre of the blast, world space.</param>
        /// <param name="energy">Its energy in the middle, J. <see cref="RuptureBlast.Share"/> says how much of it reaches a point.</param>
        /// <param name="radius">How far it reaches, m (see <see cref="RuptureBlast.RadiusFor"/>).</param>
        /// <param name="thrown">Bodies for the blast to throw outward.</param>
        /// <returns>The mass freed, kg.</returns>
        float Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown);
    }
}
