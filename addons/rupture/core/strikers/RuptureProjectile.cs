// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A physical projectile (a ball, a slug, a wrecking ball, a vehicle's hull): a real rigid body whose own
    /// mass and velocity break what it strikes. Each physics step it asks every <see cref="IRuptureTarget"/>
    /// it will reach to break first, so that it meets the freed fragments and the physics engine hands its
    /// momentum to them by contact. One as small as a bullet strikes only the first thing on its way.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Projectile")]
    [DefaultExecutionOrder(TurnOrder.Projectile)]
    [RequireComponent(typeof(Rigidbody))]
    [HelpURL(Manual.Components + "RuptureProjectile.md")]
    [DisallowMultipleComponent]
    public class RuptureProjectile : RuptureComponent, ITakesTurns
    {
        /// <summary>Slower than this it breaks nothing, m/s.</summary>
        internal const float Slowest = 0.5f;

        /// <inheritdoc />
        public override string Hint => "A rigid body that breaks what it runs into: the heavier and faster, the more. Tick Vehicle for something that is driven into buildings.";

        /// <inheritdoc />
        public override string Status => body ? $"{body.linearVelocity.magnitude:0.0} m/s, {body.mass:0} kg{(IsVehicle ? ", a vehicle" : "")}" : null;

        /// <summary>One as small as a bullet leaves a mark on what it strikes and does not break. How small and how fast: see <see cref="RuptureMarks"/>.</summary>
        [Tooltip("One as small as a bullet leaves a mark on what it strikes and does not break. How small and how fast: see Rupture Marks.")]
        public bool leavesMarks = true;

        /// <summary>Treat it as a vehicle (true) even when its colliders are not on the vehicles' layer. A vehicle also breaks what overlaps the space its hull is about to occupy, and what its jointed parts sweep into.</summary>
        [Header("Vehicles")]
        [Tooltip("Treat it as a vehicle (true) even when its colliders are not on the vehicles' layer. A vehicle also breaks what overlaps the space its hull is about to occupy, and what its jointed parts sweep into.")]
        [UnityEngine.Serialization.FormerlySerializedAs("machine")]
        public bool vehicle = false;
        /// <summary>Vehicles: height above the bottom of the hull that is driven over, not rammed, m.</summary>
        [Tooltip("Vehicles: height above the bottom of the hull that is driven over, not rammed, m.")]
        [UnityEngine.Serialization.FormerlySerializedAs("underfoot")]
        public float drivesOver = 0.25f;
        /// <summary>Vehicles: space cleared above the hull, m.</summary>
        [Tooltip("Vehicles: space cleared above the hull, m.")]
        public float headroom = 0.4f;

        // What a sweep met: each thing, how near the nearest of it is, and the hits on it in the order they were given.
        static readonly List<(IRuptureTarget thing, float near, int at)> met = new();
        static readonly Dictionary<IRuptureTarget, float> nearestOf = new();
        static readonly System.Comparison<(IRuptureTarget thing, float near, int at)> nearestThingFirst = (a, b) => (a.near, a.at).CompareTo((b.near, b.at));
        static readonly Turns<RuptureProjectile> turns = new();
        int ITakesTurns.Place { get; set; }

        Rigidbody body;
        VehicleHull hull;
        BulletFlight flight;                // of one as small as a bullet
        Vector3 made;                       // where it began
        bool hasBegun;
        Seldom<Collider[]> colliders;       // (parts are added to a vehicle, rarely)
        Seldom<bool> onVehicleLayer;        // (its colliders are put there after it is built)

        bool IsVehicle => vehicle || onVehicleLayer.Value;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            made = transform.position;
            // Speculative: it must not tunnel, but sweep-based CCD would stop it dead at the first of many
            // small fragments each step instead of ploughing through them.
            // (Not a bullet. Fired from within a physics step it takes that step before its flight begins, and would be
            // turned off its way by all it passes. Its flight sweeps that step afterwards.)
            bool isBullet = Reach(GetComponentsInChildren<Collider>(), transform.forward) <= BulletFlight.Widest;
            body.collisionDetectionMode = isBullet ? CollisionDetectionMode.Discrete : CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            hull = new VehicleHull(this, body);
            colliders = new Seldom<Collider[]>(GetComponentsInChildren<Collider>);
            onVehicleLayer = new Seldom<bool>(() =>
            {
                int layer = RuptureManager.VehicleLayer;
                var first = GetComponentInChildren<Collider>();
                return layer != 0 && first && first.gameObject.layer == layer;
            });
        }

        void Start() => Begin();

        // (Its size is known by now. What is no bullet has nothing to do with marks, and is not told of what it touches.
        // One fired from within a step may have its first turn in that step, before Unity starts it.)
        void Begin()
        {
            if (hasBegun) return;
            hasBegun = true;
            if (IsVehicle) return;
            float reach = Reach(transform.forward);
            if (reach <= BulletFlight.Widest) flight = new BulletFlight(this, body, made);
            if (leavesMarks && RuptureMarks.IsBullet(reach)) gameObject.AddComponent<ProjectileMarks>();
        }

        void OnEnable() => turns.Add(this);

        void OnDisable() => turns.Remove(this);

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            using var perf = RupturePerf.Measure("Projectile.FixedUpdate");
            Begin();
            if (flight != null && flight.Step()) return;
            bool isVehicle = IsVehicle;
            if (isVehicle) hull.SweepParts();
            Vector3 v = body.linearVelocity;
            float speed = v.magnitude;
            if (speed < Slowest) return;
            Vector3 way = v / speed;
            float ahead = GoesInAStep(speed);
            // Everything it will reach this step, not only the nearest: one held piece left standing in its
            // path would stop it dead.
            var hits = body.SweepTestAll(way, ahead, QueryTriggerInteraction.Ignore);
            if (!isVehicle) KeepFromTunnelling(hits.Length > 0);
            Vector3 first = hits.Length > 0 ? hits[0].point : body.worldCenterOfMass + way * ahead;
            bool broke = StrikeAll(hits, v, way, ref first);
            if (isVehicle && hull.ClearAhead(way, speed, ahead)) broke = true;
            if (!broke) return;
            Physics.SyncTransforms();
            RuptureEvents.RaiseStruck(first, v);
        }

        // Speculative contacts also push it aside from what it only flies past. With nothing on its way it does without them.
        void KeepFromTunnelling(bool meets)
        {
            var mode = meets ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.Discrete;
            if (body.collisionDetectionMode != mode) body.collisionDetectionMode = mode;
        }

        // Strikes what a sweep met. Returns whether any of it broke, and where the nearest of that was.
        bool StrikeAll(RaycastHit[] hits, Vector3 v, Vector3 way, ref Vector3 first)
        {
            float reach = -1f, nearest = float.MaxValue;
            bool broke = false;
            Sort(hits);
            for (int i = 0; i < met.Count; i++)
            {
                var hit = hits[met[i].at];
                // (Asked anew: what the last blow broke may have handed this over to another.)
                var other = hit.collider ? hit.collider.GetComponentInParent<IRuptureTarget>() : null;
                if (other == null) continue;
                if (reach < 0f) reach = Reach(way);
                if (!other.StruckBy(body, hit.point, hit.normal, Mathf.Abs(Vector3.Dot(v, hit.normal)), reach)) continue;
                broke = true;
                if (hit.distance >= nearest) continue;
                nearest = hit.distance;
                first = hit.point;
            }

            return broke;
        }

        // The nearest thing first, for the wall in front takes the blow before the one behind it: Unity gives them in no order. What it
        // hits of one thing stays in the order given.
        static void Sort(RaycastHit[] hits)
        {
            met.Clear();
            nearestOf.Clear();
            for (int i = 0; i < hits.Length; i++)
            {
                var thing = hits[i].collider.GetComponentInParent<IRuptureTarget>();
                if (thing == null) continue;
                nearestOf[thing] = Mathf.Min(hits[i].distance, nearestOf.TryGetValue(thing, out float near) ? near : float.MaxValue);
                met.Add((thing, 0f, i));
            }

            if (nearestOf.Count < 2) return;
            float last = float.MinValue;
            bool inOrder = true;
            for (int i = 0; i < met.Count; i++)
            {
                float near = nearestOf[met[i].thing];
                met[i] = (met[i].thing, near, met[i].at);
                inOrder &= near >= last || met.FindIndex(m => m.thing == met[i].thing) < i;
                last = Mathf.Max(last, near);
            }

            if (!inOrder) met.Sort(nearestThingFirst);
        }

        /// <summary>How far ahead of a body its way is cleared in one step, m: a little farther than it goes.</summary>
        internal static float GoesInAStep(float speed) => speed * Time.fixedDeltaTime * 1.5f + 0.02f;

        /// <summary>Its reach across its direction of travel, m: the radius of a disc with its frontal area.</summary>
        internal float Reach(Vector3 way) => Reach(colliders.Value, way);

        static float Reach(Collider[] of, Vector3 way)
        {
            if (!Colliders.TryBoundsOf(of, out var round)) return 0.1f;
            Vector3 e = round.extents;
            float area = 4f * (Mathf.Abs(way.x) * e.y * e.z + Mathf.Abs(way.y) * e.x * e.z + Mathf.Abs(way.z) * e.x * e.y);
            return Mathf.Sqrt(area / Mathf.PI);
        }
    }
}
