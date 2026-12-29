// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Loose parts of a baked building on their way out of the scene: the small ones, once they have been there for long enough
    /// (<see cref="BakedBuilding.pieceLife"/>), and the oldest past the cap on settled rubble.
    /// </summary>
    sealed class LeavingParts
    {
        readonly BakedBuilding building;
        readonly BuildingBodies bodies;

        const int MostBegin = 6;            // in one physics step: neither the sight of it nor its cost comes in one moment
        const float Touches = 0.05f;        // m
        static Collider[] nearby = new Collider[64];
        static readonly List<BakedBody> onIt = new();

        /// <summary>Initializes a new instance of the <see cref="LeavingParts"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal LeavingParts(BakedBuilding building)
        {
            this.building = building;
            bodies = building.bodies;
        }

        bool SmallOnesLeave => building.pieceLife > 0f && building.pieceEnd != PieceEnd.Freeze;

        /// <summary>Whether a part leaves by itself after a while. (Until then it stays a body: what is merged into the ground stays there. One that hangs in a field does not leave as long as it does.)</summary>
        internal bool IsTimed(BakedBody body) => SmallOnesLeave && body.rb.mass < building.pieceLifeBelow && !body.left.Hangs;

        /// <summary>The same for the chunks that crumble off, which are no bodies: they are all small.</summary>
        internal ChunkLife OfChunks => SmallOnesLeave ? new ChunkLife(building.pieceLife, building.lifeFromRest, building.pieceEnd, building.endTime) : default;

        /// <summary>One physics step of all that leave.</summary>
        internal void Step()
        {
            float now = building.Clock;
            bool some = SmallOnesLeave;
            int begun = 0;
            foreach (var body in bodies.all)
            {
                if (!body.active) continue;
                if (body.IsLeaving) Leave(body, now);
                else if (some && HasHadItsTime(body, now) && begun++ < MostBegin) Begin(body, building.pieceEnd, building.endTime);
            }
        }

        bool HasHadItsTime(BakedBody body, float now)
        {
            if (!IsTimed(body) || BuildingRubble.IsMerging(body)) { body.smallSince = -1f; return false; }
            // (Once it counts it goes on counting: what lies in a heap is nudged each time something under it goes.)
            if (body.smallSince < 0f && (!building.lifeFromRest || body.Lies)) body.smallSince = now;
            return body.smallSince >= 0f && now - body.smallSince >= building.pieceLife;
        }

        /// <summary>A part begins to leave. What lies on it moves again.</summary>
        /// <param name="body">The part.</param>
        /// <param name="how">How it goes.</param>
        /// <param name="takes">How long that takes, s.</param>
        internal void Begin(BakedBody body, PieceEnd how, float takes)
        {
            float now = building.Clock;
            if (how == PieceEnd.Sink) BuildingBodies.Freeze(body, now);
            body.leavesSince = now;     // (first: else what lies on it would wake it in its turn)
            float foot = LetGoOf(body);
            BuildingBodies.LiesNoMore(body);
            if (how == PieceEnd.Remove) { bodies.Vanish(body, wake: false); return; }
            body.leavesIn = Mathf.Max(0.1f, takes);
            body.leavesBy = how;
            body.sinkStart = body.rb.position;
            Vector3 middle = body.Centre;
            body.shrinksTo = body.transform.InverseTransformPoint(new Vector3(middle.x, foot, middle.z));
            // (One that still falls goes on falling as it shrinks, and lands on what is under it.)
            if (!body.frozen) return;
            foreach (var box in body.boxes) box.enabled = false;
            foreach (var hull in body.hulls) hull.gameObject.SetActive(false);
        }

        void Leave(BakedBody body, float now)
        {
            float t = (now - body.leavesSince) / body.leavesIn;
            if (t >= 1f) { bodies.Vanish(body, wake: false); return; }
            if (body.leavesBy == PieceEnd.Shrink) { body.shrunk = t; return; }
            // (Moved in the physics engine itself, now. What is moved by its transform Unity hands over later, in an order
            // that hangs on where the frames fall, and then the engine works out other piles in another order too.)
            body.rb.position = body.sinkStart + Vector3.down * (t * (body.radius * 2f + 0.3f));
        }

        // Every part that lies still on this one moves again. Returns how high the foot of this one is.
        static float LetGoOf(BakedBody body)
        {
            float foot = float.MaxValue;
            onIt.Clear();
            for (int i = 0; i < body.boxesUsed; i++) FeelRound(body, body.boxes[i], ref foot);
            for (int i = 0; i < body.hullsUsed; i++) FeelRound(body, body.hulls[i], ref foot);
            // (Always in the same order, whatever the physics engine found first.)
            onIt.Sort((a, b) => a.building == b.building ? a.id.CompareTo(b.id) : ((ITakesTurns)a.building).Place.CompareTo(((ITakesTurns)b.building).Place));
            foreach (var other in onIt) other.building.bodies.Unfreeze(other);
            return foot;
        }

        static void FeelRound(BakedBody body, Collider mine, ref float foot)
        {
            Bounds box = mine.bounds;
            foot = Mathf.Min(foot, box.min.y);
            int n = RuptureWorld.Physics.AllInBox(box.center, box.extents + Vector3.one * Touches, Quaternion.identity, ref nearby);
            for (int i = 0; i < n; i++)
            {
                var other = nearby[i].attachedRigidbody ? nearby[i].attachedRigidbody.GetComponent<BakedBody>() : null;
                if (other && other != body && other.frozen && nearby[i].bounds.max.y > box.center.y && !onIt.Contains(other)) onIt.Add(other);
            }
        }
    }
}
