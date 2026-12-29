// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    /// <summary>What a vehicle breaks besides what it runs into head on (see <see cref="RuptureProjectile.vehicle"/>).</summary>
    sealed class VehicleHull
    {
        static Collider[] met = new Collider[64];

        readonly RuptureProjectile vehicle;
        readonly Rigidbody body;
        readonly Seldom<Collider[]> own;    // of the hull itself
        readonly Seldom<Rigidbody[]> parts; // jointed to it

        /// <summary>Initializes a new instance of the <see cref="VehicleHull"/> class.</summary>
        /// <param name="vehicle">The vehicle.</param>
        /// <param name="body">The body of its hull.</param>
        internal VehicleHull(RuptureProjectile vehicle, Rigidbody body)
        {
            this.vehicle = vehicle;
            this.body = body;
            own = new Seldom<Collider[]>(() => Array.FindAll(vehicle.GetComponentsInChildren<Collider>(), c => c.attachedRigidbody == body && !c.isTrigger));
            parts = new Seldom<Rigidbody[]>(() => Array.FindAll(vehicle.GetComponentsInChildren<Rigidbody>(),
                one => one != body && !one.isKinematic && !one.GetComponent<RuptureProjectile>()));
        }

        /// <summary>
        /// Breaks what stands in the space the hull is about to take up. A sweep along its motion finds what it will run
        /// into head on. It does not find what it is driving up under or squeezing past: a floor slab over a vehicle taller
        /// than the storey shows the sweep only its underside, at no closing speed, and the vehicle wedged under it. What
        /// is under it, it drives over: the bottom of the hull is left out.
        /// </summary>
        /// <param name="way">The way it goes.</param>
        /// <param name="speed">How fast, m/s: it strikes at its full speed.</param>
        /// <param name="ahead">How far ahead, m.</param>
        /// <returns>Whether anything broke.</returns>
        internal bool ClearAhead(Vector3 way, float speed, float ahead)
        {
            if (!Colliders.TryBoundsOf(own.Value, out var space)) return false;
            float lift = Mathf.Min(vehicle.drivesOver, space.size.y * 0.5f);
            // (and a little head-room: a vehicle pitching as it hits reaches higher than it stands)
            space.SetMinMax(new Vector3(space.min.x, space.min.y + lift, space.min.z), space.max + Vector3.up * vehicle.headroom);
            space.center += way * ahead;
            int n = RuptureWorld.Physics.AllInBox(space.center, space.extents, Quaternion.identity, ref met);
            bool broke = false;
            float reach = -1f;
            for (int i = 0; i < n; i++)
            {
                var c = met[i];
                if (!c || c.attachedRigidbody) continue;   // standing things only: loose ones meet the sweeps
                var other = c.GetComponentInParent<IRuptureTarget>();
                // (Rubble on the layer vehicles drive through is not in its way.)
                if (other == null || (other is RubbleTarget && c.gameObject.layer > 0 && c.gameObject.layer == RuptureManager.DebrisLayer)) continue;
                if (reach < 0f) reach = vehicle.Reach(way);
                if (other.StruckBy(body, Colliders.Closest(c, body.worldCenterOfMass), -way, speed, reach)) broke = true;
            }

            return broke;
        }

        /// <summary>
        /// The turntable, the boom and anything else jointed to the hull are bodies of their own, and they reach a building
        /// first. Without this they met it as plain rigid bodies, a standing wall held them, and through the joints the
        /// whole vehicle lost half its speed in one step although the hull itself had cleared its path. Each sweeps its own
        /// way ahead, with the vehicle's weight behind it.
        /// </summary>
        internal void SweepParts()
        {
            Vector3 v = body.linearVelocity;
            float speed = v.magnitude, reach = -1f;
            Vector3 way = speed > 1e-3f ? v / speed : vehicle.transform.forward, at = default;
            bool broke = false;
            foreach (var part in parts.Value) if (part) Sweep(part, way, ref reach, ref broke, ref at);
            if (!broke) return;
            Physics.SyncTransforms();
            // One blow told for the step, as for the hull's own.
            RuptureEvents.RaiseStruck(at, body.linearVelocity);
        }

        // One part's way ahead. Notes where the first thing broke.
        void Sweep(Rigidbody part, Vector3 hullWay, ref float reach, ref bool broke, ref Vector3 at)
        {
            Vector3 v = part.linearVelocity;
            float speed = v.magnitude;
            if (speed < RuptureProjectile.Slowest) return;
            foreach (var hit in part.SweepTestAll(v / speed, RuptureProjectile.GoesInAStep(speed), QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody && !hit.rigidbody.isKinematic) continue;
                var other = hit.collider.GetComponentInParent<IRuptureTarget>();
                if (other == null) continue;
                if (reach < 0f) reach = vehicle.Reach(hullWay);
                if (!other.StruckBy(body, hit.point, hit.normal, Mathf.Abs(Vector3.Dot(v, hit.normal)), reach)) continue;
                if (!broke) at = hit.point;
                broke = true;
            }
        }
    }
}
