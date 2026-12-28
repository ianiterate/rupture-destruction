// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Tells a blow from a near miss. For a body with speculative contacts, which keep a fast one from going through things, Unity
    /// tells of a collision with all that is within one step of it, to its sides too: a ball that flies past a column at two metres "strikes"
    /// it. Unity tells of it once, so this follows the two until they meet or part. Added at run time, not meant to be added by hand.
    /// </summary>
    [AddComponentMenu("")]
    sealed class NearMiss : MonoBehaviour
    {
        const float Touching = 0.03f;       // m: nearer than this they touch
        const int MostLooks = 32;           // along the way of one step

        IStruck waits;
        Collider mine, theirs;

        /// <summary>Passes a collision that begins on, now or once the two really meet.</summary>
        /// <param name="to">Who heard of it.</param>
        /// <param name="collision">What Unity told.</param>
        /// <typeparam name="T">A component.</typeparam>
        internal static void Tell<T>(T to, Collision collision)
            where T : Component, IStruck
        {
            if (collision.contactCount == 0) return;
            var told = new Meeting(collision);
            // (They came near before, parted, and are here again.)
            if (to.TryGetComponent<NearMiss>(out _)) Forget(to, told.theirs);
            if (Met(collision, told)) { to.Struck(told); return; }
            var miss = to.gameObject.AddComponent<NearMiss>();
            miss.waits = to;
            miss.mine = told.mine;
            miss.theirs = told.theirs;
        }

        /// <summary>Whether a <see cref="RuptureProjectile"/> is only on its way past. What it reaches it strikes itself, just before contact.</summary>
        /// <param name="collision">What Unity told.</param>
        internal static bool IsPassing(Collision collision) =>
            collision.rigidbody && collision.contactCount > 0 && collision.rigidbody.TryGetComponent<RuptureProjectile>(out _) && !Met(collision, new Meeting(collision));

        static void Forget<T>(T of, Collider theirs)
            where T : Component, IStruck
        {
            foreach (var miss in of.GetComponents<NearMiss>()) if (miss.theirs == theirs && ReferenceEquals(miss.waits, of)) miss.End();
        }

        void FixedUpdate()
        {
            if (!mine || !theirs || !(waits as Component)) { End(); return; }
            Vector3 speed = SpeedOf(theirs) - SpeedOf(mine), way = speed * Time.fixedDeltaTime;
            if (Meet(mine, mine.transform.position, theirs, theirs.transform.position, way, out var back))
            {
                var blow = new Meeting(mine, theirs, Colliders.Closest(mine, theirs.bounds.center), -back, speed);
                End();
                waits.Struck(blow);
                return;
            }

            Vector3 from = theirs.bounds.center;
            if (Vector3.Dot(way, Colliders.Closest(mine, from) - from) <= 0f) End();
        }

        // (It is gone only at the end of the frame, and there may be more steps before that.)
        void End()
        {
            theirs = null;
            Destroy(this);
        }

        // Whether they touch, or did so on their way in the step that has just been.
        static bool Met(Collision collision, in Meeting told)
        {
            for (int i = 0; i < collision.contactCount; i++) if (collision.GetContact(i).separation < Touching) return true;
            if (!told.mine || !told.theirs) return true;
            // (The normal goes from the other one to this one, and so does the way the other one comes.)
            Vector3 way = told.closing * Time.fixedDeltaTime;
            if (Vector3.Dot(way, told.normal) < 0f) way = -way;
            return Meet(told.mine, Before(told.mine), told.theirs, Before(told.theirs), way, out _);
        }

        // Whether one collider runs into another on its way, and which way it would have to go to get out of it.
        static bool Meet(Collider mine, Vector3 mineAt, Collider theirs, Vector3 theirsAt, Vector3 way, out Vector3 back)
        {
            int looks = Mathf.Clamp(Mathf.CeilToInt(way.magnitude / Mathf.Max(0.01f, 0.5f * Mathf.Min(Thin(mine), Thin(theirs)))), 1, MostLooks);
            for (int i = 0; i <= looks; i++)
            {
                if (Physics.ComputePenetration(theirs, theirsAt + (way * i / looks), theirs.transform.rotation, mine, mineAt, mine.transform.rotation, out back, out _)) return true;
            }

            back = default;
            return false;
        }

        // Where a collider was before the step: a body has gone as fast as it goes now.
        static Vector3 Before(Collider c) => c.transform.position - (SpeedOf(c) * Time.fixedDeltaTime);

        static Vector3 SpeedOf(Collider c)
        {
            var body = c.attachedRigidbody;
            return body ? body.linearVelocity : Vector3.zero;
        }

        // Half its thinnest side, m.
        static float Thin(Collider c)
        {
            Vector3 e = c.bounds.extents;
            return Mathf.Min(e.x, e.y, e.z);
        }
    }
}
