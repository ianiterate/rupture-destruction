// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    /// <summary>What strikes, blasts and tools ask of colliders.</summary>
    static class Colliders
    {
        /// <summary>
        /// The point of a collider nearest to a point. Unity cannot answer for a mesh collider that is not convex: there the
        /// nearest point of its bounds stands in.
        /// </summary>
        /// <param name="c">The collider.</param>
        /// <param name="point">The point, world space.</param>
        /// <returns>A point on it, or the point itself if that is inside it.</returns>
        internal static Vector3 Closest(Collider c, Vector3 point) =>
            c is MeshCollider { convex: false } ? c.ClosestPointOnBounds(point) : c.ClosestPoint(point);

        /// <summary>Whether a collider is there, switched on, and stops what runs into it. (The bounds of one that is switched off are at the scene's origin.)</summary>
        /// <param name="c">The collider, or one that is gone.</param>
        /// <returns>False for a trigger too.</returns>
        internal static bool IsSolid(Collider c) => c && c.enabled && !c.isTrigger;

        /// <summary>The box round the solid ones among some colliders.</summary>
        /// <param name="some">The colliders.</param>
        /// <param name="round">The box, world space.</param>
        /// <returns>False when none of them is solid.</returns>
        internal static bool TryBoundsOf(IReadOnlyList<Collider> some, out Bounds round)
        {
            round = default;
            bool any = false;
            for (int i = 0; i < some.Count; i++)
            {
                if (!IsSolid(some[i])) continue;
                if (any) round.Encapsulate(some[i].bounds);
                else round = some[i].bounds;
                any = true;
            }

            return any;
        }

        /// <summary>How large what strikes with a collider is where it strikes, m: half its middle side, and never more than a boulder's.</summary>
        /// <param name="c">The collider.</param>
        /// <returns>m.</returns>
        internal static float RadiusOf(Collider c)
        {
            Vector3 e = c.bounds.extents;
            return Mathf.Clamp(e.x + e.y + e.z - Mathf.Max(e.x, e.y, e.z) - Mathf.Min(e.x, e.y, e.z), 0.02f, 0.8f);
        }

        /// <summary>How far an object's solid colliders are from a point, those of its children too.</summary>
        /// <param name="of">The object.</param>
        /// <param name="point">The point, world space.</param>
        /// <param name="at">Where on them that is nearest.</param>
        /// <returns>The distance, m. Infinite: it has none that is switched on.</returns>
        internal static float Nearest(Component of, Vector3 point, out Vector3 at)
        {
            at = point;
            float nearest = float.PositiveInfinity;
            using var kept = ListPool<Collider>.Get(out var all);
            of.GetComponentsInChildren(all);
            foreach (var c in all)
            {
                if (!IsSolid(c)) continue;
                Vector3 p = Closest(c, point);
                float d = (p - point).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                at = p;
            }

            return Mathf.Sqrt(nearest);
        }
    }
}
