// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How a <see cref="RuptureProjectile"/> as small as a bullet flies. It goes several metres in one physics step. Clearing
    /// the whole of that way, as for a ball, breaks what stands behind the thing it strikes too, and the physics engine's own
    /// look ahead turns it off its way on what it only passes. So it is swept here: only the first thing on its way is struck,
    /// and it is put against what is then the first, where the engine hands over its momentum by contact.
    /// </summary>
    sealed class BulletFlight
    {
        /// <summary>The radius of the widest projectile that flies like this, m.</summary>
        internal const float Widest = 0.06f;

        /// <summary>The radius of a usual bullet with the hole it makes, m.</summary>
        internal const float Usual = 0.012f;

        // How often in a step what it strikes may give way to something else behind it that it can strike.
        const int MostStruck = 4;
        // What it strikes again no more than this behind the last blow has not given way, m.
        const float SamePlace = 0.05f;
        // One that goes no farther than this in a step, m, has nothing of all this and flies as any other projectile.
        const float Short = 0.25f;

        readonly RuptureProjectile projectile;
        readonly Rigidbody body;
        Vector3 from;       // where it was at the begin of the last step: where it was made, or put against something

        /// <summary>Initializes a new instance of the <see cref="BulletFlight"/> class.</summary>
        /// <param name="projectile">The projectile.</param>
        /// <param name="body">Its body.</param>
        /// <param name="made">Where it was made.</param>
        internal BulletFlight(RuptureProjectile projectile, Rigidbody body, Vector3 made)
        {
            this.projectile = projectile;
            this.body = body;
            from = made;
        }

        /// <summary>Its flight in the coming step.</summary>
        /// <returns>False if it is too slow for that: it is a projectile as any other.</returns>
        internal bool Step()
        {
            Vector3 v = body.linearVelocity, gone = v * Time.fixedDeltaTime;
            float ahead = gone.magnitude;
            bool isFast = ahead > Short;
            if (!isFast) return false;
            // (The engine does not look ahead for it: it finds only what the bullet was put against.)
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            // The last step took it on unswept: what a contact left of its speed did, or it was fired from within that step.
            // It goes that way now. (Not if it is elsewhere: a game that fires it again has put it there.)
            if ((body.position - from - gone).magnitude < ahead * 0.1f) body.position = from;
            Vector3 way = gone / ahead;
            float reach = projectile.Reach(way);
            IRuptureTarget last = null;
            float lastAt = 0f;
            int struck = 0;
            while (body.SweepTest(way, out var hit, ahead, QueryTriggerInteraction.Ignore))
            {
                var target = struck++ < MostStruck ? hit.collider.GetComponentInParent<IRuptureTarget>() : null;
                bool again = target == last && hit.distance < lastAt + SamePlace;      // (a building is one target, and has walls behind its windows)
                if (target == null || again || !target.StruckBy(body, hit.point, hit.normal, Mathf.Abs(Vector3.Dot(v, hit.normal)), reach))
                {
                    from = body.position + way * hit.distance;
                    body.position = from;
                    return true;
                }

                last = target;
                lastAt = hit.distance;
                Physics.SyncTransforms();
                RuptureEvents.RaiseStruck(hit.point, v);
                // It goes on with what the first has left it.
                v = body.linearVelocity;
                gone = v * Time.fixedDeltaTime;
                ahead = gone.magnitude;
            }

            from = body.position + gone;
            return true;
        }
    }
}
