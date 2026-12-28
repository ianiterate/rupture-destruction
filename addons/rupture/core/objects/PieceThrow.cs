// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How fast a piece goes as it comes loose: with what struck the object, and away from its middle.</summary>
    sealed class PieceThrow
    {
        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly ObjectCutting cutting;

        /// <summary>What a field has pushed all of it with since it was damaged enough to break, m/s: its pieces take that along.</summary>
        internal Vector3 pushed;

        Vector3 middle;
        float farthest;

        /// <summary>Initializes a new instance of the <see cref="PieceThrow"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PieceThrow(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            cutting = target.Cutting;
        }

        /// <summary>The middle of all its pieces, and how far from it the farthest is.</summary>
        internal void FindMiddle()
        {
            farthest = 0f;
            if (target.openSpeed <= 0f) return;
            Vector3 sum = Vector3.zero;
            float volume = 0f;
            foreach (var a in cutting.arrays) { sum += a.Centre * a.volume; volume += a.volume; }
            middle = sum / Mathf.Max(1e-12f, volume);
            foreach (var a in cutting.arrays) farthest = Mathf.Max(farthest, (a.Centre - middle).magnitude);
        }

        /// <summary>What a piece is given on top of what threw it. (By the way it is turned now: it may have come loose from a falling part.)</summary>
        internal Vector3 Opening(int i, Quaternion turned) =>
            farthest > 1e-6f ? turned * ((cutting.arrays[i].Centre - middle) * (target.openSpeed / farthest)) : Vector3.zero;

        /// <summary>What a piece takes of the speed of what struck the object: less the further it is from the point struck, and nothing beyond this reach.</summary>
        internal static Vector3 Thrown(Vector3 velocity, Vector3 centre, Vector3 point, float reach) =>
            velocity * (0.6f * Mathf.Clamp01(1f - Vector3.Distance(centre, point) / reach));

        /// <summary>How far a blow on the whole object throws its pieces, m.</summary>
        internal float Reach => Mathf.Max(0.3f, Geometry.Scaled(solid.Source.bounds, solid.Scale).extents.magnitude);
    }
}
