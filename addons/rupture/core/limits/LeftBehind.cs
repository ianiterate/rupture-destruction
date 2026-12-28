// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Finds the loose parts that a camera has left behind, and stops them or takes them away. Not those that something
    /// lies on which stays, and not those that may yet come down on a building in view.
    /// </summary>
    sealed class LeftBehind
    {
        const int PathSteps = 8;                // straight stretches its fall is followed in
        const float FarthestAhead = 8f;         // s

        readonly OutOfView view = new();
        readonly List<LeftPart> parts = new();                  // to be stopped or taken away in this step
        readonly Dictionary<Rigidbody, int> going = new();      // all that is left behind, and which of those parts it is (-1: it lies stopped already)
        readonly Queue<(Bounds round, float middle)> staying = new();   // what stays, and may lie on something that is going
        readonly HashSet<Rigidbody> asked = new();
        readonly List<Bounds> aims = new();                     // the buildings in view
        readonly List<LeftPart> held = new();
        static readonly List<Collider> own = new();
        static Collider[] touching = new Collider[64];
        bool aimsFound;

        /// <summary>Parts that are stopped now, and go on when the camera comes near.</summary>
        internal int Held { get; private set; }

        /// <summary>One physics step, after everything else of Rupture had its turn.</summary>
        internal void Step(RuptureManager manager, Camera camera)
        {
            using var perf = RupturePerf.Measure("Manager.LeftBehind");
            view.Look(camera);
            parts.Clear(); going.Clear(); staying.Clear(); aims.Clear(); held.Clear();
            aimsFound = false;
            bool wentOn = LookAtAll(manager, Time.fixedDeltaTime);
            if (parts.Count > 0) LeaveSomeAlone();
            foreach (var part in parts)
            {
                if (part == null) continue;
                if (manager.removeBehind) part.TakeAway();
                else part.Hold();
                if (part.held) held.Add(part);
            }

            // (One that lay on a part that goes on again was let go with it.)
            Held = held.FindAll(p => p.held).Count;
            // Last, for it takes parts away: before, it could take one that was still to be stopped here.
            if (wentOn) BodyBudget.Keep();
        }

        // Every loose part there is. Returns whether one goes on again.
        bool LookAtAll(RuptureManager manager, float dt)
        {
            bool wentOn = false;
            foreach (var building in BakedBuilding.All)
            {
                if (building.IsReplayed) continue;
                building.bodies.outFor = view.Outside(building.WorldBounds) > 0f ? building.bodies.outFor + dt : 0f;
                foreach (var body in building.bodies.all)
                    if (body.active && !body.IsLeaving) wentOn |= Look(body.left, body.frozen, manager, dt);
            }

            foreach (var part in manager.LooseParts()) wentOn |= Look(part, false, manager, dt);
            return wentOn;
        }

        // Not all that is behind the camera is stopped: takes the others out of `parts`.
        void LeaveSomeAlone()
        {
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].IsPushed || MayHitWhatIsSeen(parts[i])) LeaveAlone(parts[i].body);
            if (RoundAll(out var round)) KeepWhatCarries(round);
        }

        /// <summary>Everything that was stopped goes on: the option was switched off.</summary>
        internal void LetAllGoOn(RuptureManager manager)
        {
            foreach (var building in BakedBuilding.All)
            {
                building.bodies.outFor = 0f;
                foreach (var body in building.bodies.all)
                    if (body.active && !body.left.Hangs) { body.left.GoOn(); body.left.outFor = 0f; }
            }
            foreach (var part in manager.LooseParts()) { part.GoOn(); part.outFor = 0f; }
            Held = 0;
            BodyBudget.Keep();
        }

        // Returns whether it goes on again.
        bool Look(LeftPart part, bool frozen, RuptureManager manager, float dt)
        {
            if (part.Hangs) return false;
            var body = part.body;
            // (Its middle by its transform: a part made in this step has not reached the physics yet.)
            float outside = view.Outside(body.transform.TransformPoint(body.centerOfMass), part.Radius);
            part.outFor = outside > 0f ? part.outFor + dt : 0f;
            if (part.outFor < manager.behindTime - 1e-4f || outside < manager.behindDistance)
            {
                // (Before it can be seen: what hung in the air has some time to come down.)
                if (!part.held) return false;
                part.GoOn();
                return true;
            }
            // (Something else holds a body that is kinematic: a script, or it is part of something.)
            bool stopped = frozen || part.held, goes = manager.removeBehind ? stopped || !body.isKinematic : !stopped && !body.isKinematic;
            going.Add(body, goes ? parts.Count : -1);
            if (goes) parts.Add(part);
            else if (part.held) held.Add(part);
            return false;
        }

        void LeaveAlone(Rigidbody body)
        {
            int i = going[body];
            going.Remove(body);
            Stays(body);
            if (i < 0) return;
            if (parts[i].held) held.Add(parts[i]);
            parts[i] = null;
        }

        // ---- What it may hit ----

        // Whether its fall, or its toppling over, can bring it to a building that can be seen.
        bool MayHitWhatIsSeen(LeftPart part)
        {
            if (part.held) return false;   // (it was looked at when it was stopped)
            if (part.Lies) return false;
            FindAims();
            Vector3 from = part.body.transform.TransformPoint(part.body.centerOfMass), v = part.body.linearVelocity, pull = Physics.gravity;
            // (A long part turns about its foot: its far end comes down twice as far off as its middle is.)
            float reach = part.Radius > 2f ? part.Radius * 2f : part.Radius;
            foreach (var aim in aims)
            {
                var near = aim;
                near.Expand(reach * 2f);
                if (near.Contains(from) || FallsThrough(near, from, v, pull)) return true;
            }

            return false;
        }

        // Whether what falls from a place with a speed comes through a box before it is below it.
        static bool FallsThrough(Bounds box, Vector3 from, Vector3 v, Vector3 pull)
        {
            float g = Mathf.Max(0.1f, -pull.y), under = v.y * v.y + 2f * g * (from.y - box.min.y);
            if (under <= 0f) return false;   // it never gets that high
            float lasts = Mathf.Min(FarthestAhead, (v.y + Mathf.Sqrt(under)) / g);
            Vector3 at = from;
            for (int i = 1; i <= PathSteps && lasts > 0f; i++)
            {
                float t = lasts * i / PathSteps;
                Vector3 next = from + v * t + pull * (0.5f * t * t), way = next - at;
                float far = way.magnitude;
                if (far > 1e-4f && box.IntersectRay(new Ray(at, way / far), out float where) && where <= far) return true;
                at = next;
            }

            return false;
        }

        void FindAims()
        {
            if (aimsFound) return;
            aimsFound = true;
            foreach (var building in BakedBuilding.All)
                if (building.StandingPieces > 0 && view.Outside(building.WorldBounds) <= 0f) aims.Add(building.WorldBounds);
            foreach (var one in BreakableObject.Everything)
                if (one.Whole.Stands(out var bounds) && view.Outside(bounds) <= 0f) aims.Add(bounds);
        }

        // ---- What lies on it ----

        // Whatever something that stays rests on stays too, and so on down the pile. (From what stays, not from each part that
        // is going: behind a camera that is hardly anything, and a whole street may be going at once.)
        void KeepWhatCarries(Bounds round)
        {
            asked.Clear();
            int n = Touching(round);
            for (int k = 0; k < n; k++)
            {
                var c = touching[k];
                var other = c.attachedRigidbody;
                if (c is CharacterController) staying.Enqueue((c.bounds, c.bounds.center.y));
                else if (other && !going.ContainsKey(other) && asked.Add(other) && NeedsAFloor(other)) Stays(other);
            }

            while (staying.Count > 0)
            {
                var (one, middle) = staying.Dequeue();
                n = Touching(one);
                for (int k = 0; k < n; k++)
                {
                    var under = touching[k].attachedRigidbody;
                    if (under && going.ContainsKey(under) && under.worldCenterOfMass.y < middle) LeaveAlone(under);
                }
            }
        }

        // The box round all that is going. False: nothing is.
        bool RoundAll(out Bounds all)
        {
            bool any = false;
            all = default;
            foreach (var part in parts)
            {
                if (part == null) continue;
                var round = new Bounds(part.body.worldCenterOfMass, Vector3.one * (part.Radius * 2f));
                if (any) all.Encapsulate(round);
                else all = round;
                any = true;
            }

            return any;
        }

        void Stays(Rigidbody body)
        {
            body.GetComponentsInChildren(own);
            if (Colliders.TryBoundsOf(own, out var round)) staying.Enqueue((round, body.worldCenterOfMass.y));
        }

        static int Touching(Bounds round) =>
            RuptureWorld.Physics.AllInBox(round.center, round.extents + Vector3.one * 0.05f, Quaternion.identity, ref touching);

        // (A breakable thing that stands is held where it stands, not by the rubble against it.)
        static bool NeedsAFloor(Rigidbody other) => !other.isKinematic || other.TryGetComponent<BakedBody>(out _) || other.GetComponent<IRuptureTarget>() == null;
    }
}
