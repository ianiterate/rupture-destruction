// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Finds what stands between something that reaches out (a blast, a field) and what it would reach.</summary>
    static class Cover
    {
        static RaycastHit[] rays = new RaycastHit[32];

        /// <summary>Whether something stands between two places.</summary>
        /// <param name="from">Where the blast comes from.</param>
        /// <param name="to">A place of what it would reach.</param>
        /// <param name="shields">Only things on these layers give cover. None: nothing does.</param>
        /// <param name="target">What it would reach gives no cover to itself, nor does what hangs under it. May be null.</param>
        /// <param name="body">Nor does this body. May be null.</param>
        internal static bool Between(Vector3 from, Vector3 to, LayerMask shields, Transform target, Rigidbody body)
        {
            if (shields.value == 0) return false;
            Vector3 way = to - from;
            float distance = way.magnitude;
            if (distance < 0.05f) return false;
            int n = RuptureWorld.Physics.AllAlong(from, way / distance, distance - 0.02f, ref rays, shields);
            for (int i = 0; i < n; i++)
            {
                var c = rays[i].collider;
                if ((!body || c.attachedRigidbody != body) && (!target || !c.transform.IsChildOf(target))) return true;
            }

            return false;
        }
    }
}
