// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>A part of a baked building that has come loose: one rigid body carrying whole elements and single pieces. Pooled; never made by hand.</summary>
    [AddComponentMenu("")]
    public class BakedBody : MonoBehaviour, IRuptureTarget
    {
        /// <summary>The building it came from.</summary>
        public BakedBuilding building { get; internal set; }
        internal int id;
        /// <summary>A part that falls weighs on what it lands on as if once more its own weight for each so many m/s...</summary>
        internal const float SlamsAt = 3f;

        /// <summary>...up to so many times.</summary>
        internal const float MostSlam = 2f;

        internal const int SmallPart = 6;   // pieces: one of more always moves, past any limit
        internal int carries;               // pieces, those of its whole elements too
        internal bool Large => carries > SmallPart;
        internal int use;   // how many times it has been taken from the pool
        internal Vector3 heldVelocity, heldSpin;   // while a recording is played back
        internal Rigidbody rb;
        internal LeftPart left;          // for what the camera has left behind
        internal bool active;
        internal bool frozen;
        internal float born, quietSince, crackedAt, peakFall, landedOnOwn = -10f;
        internal float frozenAt;         // when it froze
        internal float smallSince = -1f; // since when its life counts, for a small one that leaves after a while (-1: it does not)
        internal float leavesSince = -1f, leavesIn;    // when it began to leave the scene (-1: it does not), and how long that takes, s
        internal PieceEnd leavesBy;
        internal Vector3 letDownAt = Vector3.positiveInfinity;   // where it was last let go again for having nothing under it
        internal Vector3 sinkStart;      // where it was as it began to sink
        internal Vector3 shrinksTo;      // the point it shrinks to, its own,
        internal float shrunk;           // and how far it is with that: 1 is nothing left
        internal float radius;      // of everything it carries, about its centre of mass
        internal int pushers;            // far heavier bodies touching it now (it does not freeze under them)
        internal Vector3 lastVelocity;   // a step ago: a big part's landing is read from how hard it was stopped
        internal bool near;
        internal bool onFoot;            // it still stands on, or turns about, what it stood on when it came loose
        internal float foot;             // that end of it (its own height), m
        internal float tall;             // how high it stood on it, m
        internal float leaned;           // the furthest it has leaned on it, degrees
        internal float falling, fallen;  // s and m, that nothing has held it up
        internal Vector3 lastSpin;
        internal float knockedAt;        // its foot was, last
        internal float slowSince = -1f, slowSpeed;   // since when it hardly moves, and how fast it did then
        internal bool firm;              // it was looked at and stays as it lies, until it moves again
        internal float nextLetDown;      // the next time it may give way because nothing holds it up
        internal float borneSince = -1f, nextWeighed;   // since when something bears it, and when it is next weighed against that
        internal readonly List<int> seams = new();   // pieces along its broken underside, where it sheds rubble as it falls
        internal bool seamsFound;
        internal float shedUntil, nextShed;
        internal BakedLean lean;    // a heavy part's: tells other buildings how it goes on leaning on them
        internal float mergeAgain;          // when it is next asked whether it can be merged
        internal RubbleField.Batch batch;   // the merge into the rubble field it is waiting for, if any
        internal bool asMerged;             // it came back out of the merged rubble and has not moved since
        internal Bounds lay;                // the box round it there, in the world
        internal readonly HashSet<int> elements = new(), pieces = new();
        internal readonly List<BoxCollider> boxes = new();
        internal readonly List<MeshCollider> hulls = new();
        internal int boxesUsed, hullsUsed;
        /// <summary>kg</summary>
        public float Mass => rb ? rb.mass : 0f;

        /// <summary>Where its centre of mass is now, from its transform (right even in the frame it was placed).</summary>
        internal Vector3 Centre => transform.TransformPoint(rb.centerOfMass);

        // Where that was found while it lay frozen, and in which step.
        Vector3 resting; int restingSince = Never;
        const int Never = -1;

        /// <summary>The same for one that lies frozen, looked up once a step: a heap that is disturbed asks each part in it hundreds of times.</summary>
        /// <param name="step">The number of the step.</param>
        internal Vector3 CentreAsItLies(int step)
        {
            if (restingSince == step) return resting;
            restingSince = step;
            return resting = Centre;
        }

        /// <summary>It lies elsewhere than it did, or carries something else.</summary>
        internal void LiesAnew() => restingSince = Never;

        /// <summary>Whether it has come to rest, for more than the moment in which it comes loose or turns back.</summary>
        internal bool Lies => frozen || (quietSince >= 0f && building.Clock - quietSince > 0.1f);

        /// <summary>Whether it is on its way out of the scene.</summary>
        internal bool IsLeaving => leavesSince >= 0f;

        /// <summary>Where what it carries is drawn: as it lies, but for one that shrinks away.</summary>
        internal Matrix4x4 Frame => shrunk > 0f ? transform.localToWorldMatrix * Matrix4x4.TRS(shrinksTo * shrunk, Quaternion.identity, Vector3.one * (1f - shrunk)) : transform.localToWorldMatrix;

        /// <summary>The same for a recording.</summary>
        internal PoseTrack.Pose Pose
        {
            get
            {
                transform.GetPositionAndRotation(out var position, out var rotation);
                if (shrunk > 0f) position = transform.TransformPoint(shrinksTo * shrunk);
                return new PoseTrack.Pose { position = position, rotation = rotation, scale = transform.lossyScale * (1f - shrunk) };
            }
        }

        /// <summary>Whether it is one whole element that came loose by itself: a wall panel, a slab.</summary>
        internal bool IsLoneElement => elements.Count == 1 && pieces.Count == 0;

        /// <summary>A striker reaching this falling part breaks it as it would the standing building.</summary>
        public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius)
            => active && building && (building.partShapes.CanBreak(this) || building.partShapes.CanBreakAgain(this)) && building.StruckBy(striker, point, normal, closingSpeed, strikerRadius);

        void OnCollisionEnter(Collision c)
        {
            if (!active || !building) return;
            // Something far heavier than it touching it (a vehicle): it must stay free to be shoved, however
            // slowly the vehicle comes. Frozen, it would stand like a rock under a hull creeping up to it.
            bool pusher = Pusher(c);
            if (pusher) pushers++;
            // Frozen rubble that something heavy lands on, or drives into, is rubble again. (Not what a field holds.)
            if (frozen)
            {
                if (left.Hangs) return;
                if (!pusher && !(c.rigidbody && !c.rigidbody.isKinematic && c.relativeVelocity.sqrMagnitude > 2.25f && c.rigidbody.mass > 0.2f * rb.mass)) return;
                building.bodies.Unfreeze(this);
                BodyBudget.Keep();
                return;
            }
            if (!NearMiss.IsPassing(c)) building.landings.Struck(this, c);
        }

        void OnCollisionExit(Collision c)
        {
            if (active && pushers > 0 && Pusher(c)) pushers--;
        }

        bool Pusher(Collision c) => c.rigidbody && !c.rigidbody.isKinematic && c.rigidbody.mass > 5f * rb.mass && !c.rigidbody.GetComponent<BakedBody>();
    }
}
