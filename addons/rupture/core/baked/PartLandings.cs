// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What happens when a loose part of a baked building touches something: whether it has landed or is still going over, and
    /// how one that landed cracks, breaks up or is crushed.
    /// </summary>
    sealed class PartLandings
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly Dice cracks;
        readonly BuildingPieces pieces;
        readonly PieceStrength strength;
        readonly PartShapes partShapes;
        readonly PartGroups groups;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;
        readonly PieceReach reached;
        readonly PieceBends bends;
        readonly GivingWay givingWay;

        /// <summary>Landings that still have to be broken up.</summary>
        internal readonly List<Impact> impacts = new();
        const float JustMade = 0.1f;            // s: until then it still touches what it broke from
        const float Anew = 0.6f;                // s after the last time that it may crack, or be knocked over, again
        const float FarBelow = 200f;            // m: what of it is nearest to there is its lowest point
        const float LeftItsFoot = 0.3f;         // s of falling freely
        const float DropsOnItsFoot = 0.25f;      // ...from as high as this, of its own height, and then turns over it
        const float FallsFreely = 0.9f;         // of gravity
        const float MostOfItsFall = 0.6f;       // of how fast it came down, lost: it has landed
        const float FootHigh = 0.2f;            // of its height, that counts as its foot
        const int MostAcross = 6;               // parts
        readonly List<float> cuts = new();

        /// <summary>Initializes a new instance of the <see cref="PartLandings"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartLandings(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            cracks = building.cracks;
            pieces = building.pieces;
            strength = building.strength;
            partShapes = building.partShapes;
            groups = building.groups;
            connectivity = building.connectivity;
            breaker = building.breaker;
            reached = building.reached;
            bends = building.bends;
            givingWay = building.givingWay;
        }

        /// <summary>None waits any more.</summary>
        internal void Forget() => impacts.Clear();

        // Where a body was struck. A lone panel that lands flat touches at its corners: it is struck in the middle of them.
        static Vector3 StruckAt(BakedBody body, Collision c)
        {
            Vector3 at = c.GetContact(0).point;
            if (!body.IsLoneElement) return at;
            for (int i = 1; i < c.contactCount; i++) at += c.GetContact(i).point;
            return at / c.contactCount;
        }

        // Which way a part went into what it touches: as it was going before that stopped it, or, hardly moving, towards what came at it.
        static Vector3 WayInto(BakedBody body, Collision c) => body.lastVelocity.sqrMagnitude > 1f ? body.lastVelocity : -c.GetContact(0).normal;

        /// <summary>A part touches something: that may be a landing, a load on what it came down on, or nothing.</summary>
        internal void Struck(BakedBody body, Collision c)
        {
            float now = building.Clock, met = c.relativeVelocity.magnitude;
            // A lone pane does not crack into parts, it shatters.
            if (partShapes.IsLonePane(body))
            {
                if (now - body.born > JustMade && met > building.breakSpeed) impacts.Add(new Impact(body, c.GetContact(0).point, met, body.rb.linearVelocity, body.lastVelocity));
                return;
            }

            if (!partShapes.CanBreak(body)) return;
            // A heavy part coming down on its own building's stump loads the storeys under it (see Storeys)...
            var onto = c.rigidbody ? null : c.collider.GetComponentInParent<BakedBuilding>();
            if (onto == building && BuildingPushes.Weighs(body, building))
            {
                body.landedOnOwn = now;
                pieces.supportDirty = true;
            }
            // ...and one coming down on another building loads that one: a tower felled onto its neighbour can
            // bring the neighbour down, not only dent it.
            else if (onto && onto != building && BuildingPushes.Weighs(body, onto))
            {
                onto.Loaded(c.GetContact(0).point, body.rb.mass * (1f + Mathf.Clamp(body.peakFall / BakedBody.SlamsAt, 0f, BakedBody.MostSlam)) * onto.pushes.BearsDown(c));
                onto.pushes.PushedBy(body, c);
            }
            // Not in its first moments (it starts touching what it broke from), nor straight after it last cracked.
            if (now - body.born < JustMade || now - body.crackedAt < Anew) return;
            // The blow: how fast the two met, and no more than the change of speed the contact really made (a part resting on another
            // presses hard without having struck it). That is its own change of speed, the impulse over its own mass: a loose brick
            // that bounces off a falling tower is no hard landing of the tower.
            float speed = Mathf.Min(c.impulse.magnitude / Mathf.Max(1f, body.rb.mass) * 2f, met);
            Vector3 point = StruckAt(body, c);
            if (speed >= building.breakSpeed * strength.OfPart(body) && IsNewBlow(body, point, speed, now)) impacts.Add(new Impact(body, point, speed, body.rb.GetPointVelocity(point), WayInto(body, c), onto));
        }

        /// <summary>
        /// Break every link of a body that crosses one of a few planes through a point. Whole elements stay whole: each goes to the
        /// side its middle is on. (Only a lone one is cut through, piece by piece.)
        /// </summary>
        internal void Crack(BakedBody body, Vector3 point, Vector3 velocity, bool acrossOnly = false)
        {
            if (body.IsLoneElement) connectivity.BreakElement(PartShapes.Only(body.elements));
            Vector3 at = body.transform.InverseTransformPoint(point);
            Vector3 up = body.transform.InverseTransformDirection(Vector3.up);
            Vector3 along = body.transform.InverseTransformDirection(velocity.sqrMagnitude > 0.01f ? velocity.normalized : Vector3.forward);
            Vector3 side = Vector3.Cross(up, along);
            if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(up, Vector3.right);
            side.Normalize();
            // Two upright planes at a random angle to each other, and a level one for anything tall.
            float turn = cracks.Next() * 180f;
            Vector3 n1 = Quaternion.AngleAxis(turn, up) * side;
            Vector3 n2 = Quaternion.AngleAxis(turn + 60f + cracks.Next() * 60f, up) * side;
            bool level = body.radius > 6f;
            // (In a large part only near the blow, if so asked: its floors tie it together further up.)
            float reach = level && building.landingCrackReach > 0f ? building.landingCrackReach : float.PositiveInfinity;
            // (Across its length: a tower's length is its own up, whichever way it has turned by now.)
            if (acrossOnly) connectivity.CutBetween(body, g => Side(partShapes.MiddleOf(body, g) - at, Vector3.up, 4));
            else
                connectivity.CutBetween(body, g =>
                {
                    Vector3 c = partShapes.MiddleOf(body, g) - at;
                    if (Mathf.Abs(Vector3.Dot(c, up)) > reach) return Side(c, up, 4) + 8;
                    return Side(c, n1, 1) | Side(c, n2, 2) | (level ? Side(c, up, 4) : 0);
                });
        }

        // On which side of a plane something lies: 0, or the number given.
        static int Side(Vector3 from, Vector3 normal, int number) => Vector3.Dot(from, normal) > 0f ? number : 0;

        /// <summary>Breaks up the landings that wait, no more of them in a step than the building allows.</summary>
        internal void Run()
        {
            using var perf = RupturePerf.Measure("Baked.RunImpacts");
            int done = 0;
            while (impacts.Count > 0 && done < building.impactsPerStep)
            {
                var blow = impacts[0];
                impacts.RemoveAt(0);
                if (!blow.body.active) continue;
                breaker.ShatterGlass(blow.body, blow.point, blow.speed);
                if (!blow.body.active || !partShapes.CanBreak(blow.body)) continue;
                done++;
                float energy = 0.5f * blow.body.rb.mass * blow.speed * blow.speed;
                bends.Struck(blow.point, -blow.velocity, energy, Mathf.Clamp(blow.speed * 0.4f, 0.5f, 5f), blow.body);
                BreakUp(blow);
                PassOn(blow, energy);
            }
        }

        // ...and what it struck breaks too, less far: its own building's stump, or another building it fell against.
        void PassOn(in Impact blow, float energy)
        {
            float reach = Mathf.Clamp(blow.speed * building.breakReach * 1.5f, 0.4f, 3f);
            for (int b = BakedBuilding.All.Count - 1; b >= 0; b--)
                if (BakedBuilding.All[b] == building || BakedBuilding.All[b] == blow.onto) BakedBuilding.All[b].landings.StruckFrom(blow, reach, BakedBuilding.All[b] == building ? float.PositiveInfinity : energy);
        }

        // It cracks apart where it struck: right through, along two or three planes through that point, into a few big parts (which
        // crack again when they land in turn), and into single pieces only close to the blow. So a storey comes down as slabs and wall
        // sections, not as one block and not as a thousand crumbs.
        void BreakUp(in Impact blow)
        {
            var body = blow.body;
            bool lone = body.IsLoneElement, toppling = GoingOver(body, blow.point, blow.speed);
            if (!toppling) body.onFoot = false;
            if (body.radius > building.splitAbove && !toppling)
            {
                if (!lone && groups.InOrder) CutInOrder(blow);
                else CrackThrough(blow, lone);
            }

            float own = Mathf.Clamp(blow.speed * building.breakReach / strength.OfPart(body), 0.4f, 2f);
            // (A lone panel is hardly larger than that reach: it chips where it struck, and the rest of it stays in big parts.)
            if (lone) own = Mathf.Min(own, Mathf.Max(0.4f, body.radius * 0.2f));
            reached.Round(blow.point, own);
            reached.all.RemoveAll(g => pieces.state[g] != body.id);
            bool crushes = body.radius > building.crushAbove && !lone;
            if (crushes && !toppling) CrushUnderside(blow);
            if (!lone) breaker.WholeElements(reached.all);
            var lands = Loosening.Struck(blow.velocity * 0.5f);
            lands.crushed = crushes;
            if (reached.all.Count > 0) breaker.Loosen(reached.all, blow.point, lands, blow.velocity * 0.5f, building.crunch);
            else if (body.active) connectivity.Resplit(body);
        }

        // From large to small: into the next smaller groups it was built of, and where it was struck a step further each time the blow
        // was twice as hard.
        void CutInOrder(in Impact blow)
        {
            var body = blow.body;
            groups.FindStruck(body, body.transform.InverseTransformPoint(blow.point), body.transform.InverseTransformDirection(blow.way));
            float hard = blow.speed / Mathf.Max(0.1f, building.breakSpeed * strength.OfPart(body));
            int next = groups.NextOf(body), last = next + Mathf.FloorToInt(Mathf.Log(Mathf.Max(1f, hard), 2f));
            connectivity.CutBetween(body, g => groups.GroupOf(pieces.elementOf[g], next, last));
        }

        void CrackThrough(in Impact blow, bool lone)
        {
            var box = partShapes.BoxOf(blow.body);
            if (!lone && blow.body.radius > building.crushAbove && PartShapes.LiesAlong(blow.body, box, out int axis)) CrackAcross(blow.body, box, axis, blow.speed);
            else Crack(blow.body, blow.point, blow.velocity);
        }

        // A big part does not land like a box: the bottom of it is crushed, as deep as it came down fast,
        // and the rest keeps coming. So a tower section telescopes into its own rubble, storey after storey.
        void CrushUnderside(in Impact blow)
        {
            var body = blow.body;
            float depth = Mathf.Clamp(blow.speed * building.crushDepth, 0.8f, 4.5f);
            Vector3 up = body.transform.InverseTransformDirection(Vector3.up), at = body.transform.InverseTransformPoint(blow.point);
            // Measured from the part's own underside, and only when it is its underside that struck: a
            // knock part-way up its side must not take out every storey below the knock.
            float bottom = partShapes.Underside(body, up);
            int near = reached.all.Count;
            if (Vector3.Dot(at, up) - bottom <= depth + 2f) reached.Underside(body, up, bottom + depth);
            // Round the blow at once, the rest of the underside after it, from there outwards.
            if (building.giveWayTime <= 0f || reached.all.Count <= near) return;
            givingWay.GiveWay(reached.all.GetRange(near, reached.all.Count - near), at, Vector3.zero, true, building.giveWayTime * 0.5f, blow.velocity * 0.5f);
            reached.all.RemoveRange(near, reached.all.Count - near);
        }

        // What still stands of a building gives way where a falling part struck it, as far as the energy of the blow pays for it.
        void StruckFrom(in Impact blow, float reach, float energy)
        {
            var near = building.WorldBounds;
            near.Expand(reach * 2f + 30f);
            if (!near.Contains(blow.point)) return;
            reached.Round(blow.point, reach);
            reached.all.RemoveAll(g => pieces.state[g] != Standing);
            if (!float.IsPositiveInfinity(energy)) reached.KeepAffordable(blow.point, energy, building.bluntEnergyCost);
            if (reached.all.Count > 0) breaker.Loosen(reached.all, blow.point, Loosening.Struck(blow.velocity * 0.3f), blow.velocity * 0.3f, building.crunch);
            bends.Struck(blow.point, blow.velocity, 0.5f * blow.body.rb.mass * blow.speed * blow.speed, reach);
        }

        /// <summary>Once a step: what has fallen freely for a while is not going over any more, it is falling.</summary>
        internal void StepFoot(BakedBody body)
        {
            if (!body.onFoot) return;
            body.leaned = Mathf.Max(body.leaned, partShapes.Leans(body));
            float gained = body.lastVelocity.y - body.rb.linearVelocity.y;
            if (gained <= FallsFreely * BakedBuilding.Pull * Time.fixedDeltaTime) { body.falling = body.fallen = 0f; return; }
            body.falling += Time.fixedDeltaTime;
            body.fallen -= body.rb.linearVelocity.y * Time.fixedDeltaTime;
            // (What loses a storey under it comes down upright on what is left of that, and only then goes over.)
            bool upright = Vector3.Angle(body.transform.up, transform.up) < PartShapes.LeansAway;
            if (upright ? body.fallen > DropsOnItsFoot * body.tall : body.falling > LeftItsFoot) body.onFoot = false;
        }

        // A long part that is going over stays in one piece on the way: it is not crushed where it pivots and a soft knock there
        // does not crack it. Only while it turns about the foot it began on: anything else it touches, and anything it touches after
        // it has left that foot, it lands on.
        bool GoingOver(BakedBody body, Vector3 point, float speed)
        {
            if (!body.onFoot || body.radius <= building.crushAbove || speed >= building.toppleLanding) return false;
            if (body.rb.worldCenterOfMass.y - point.y <= Mathf.Max(3f, body.radius * 0.3f)) return false;
            if (Vector3.Angle(body.transform.up, transform.up) <= building.toppleTilt && body.rb.angularVelocity.magnitude <= building.toppleTurn) return false;
            return body.transform.InverseTransformPoint(point).y - body.foot < Mathf.Max(1.5f, body.radius * 2f * FootHigh);
        }

        // One blow counts once, not again in the steps after it. (A knock on the foot it turns about is no landing, and does not
        // hide the landing that follows.)
        bool IsNewBlow(BakedBody body, Vector3 point, float speed, float now)
        {
            if (GoingOver(body, point, speed))
            {
                if (now - body.knockedAt < Anew) return false;
                body.knockedAt = now;
            }
            else body.crackedAt = now;
            return true;
        }

        /// <summary>
        /// A part that goes over never leaves the ground with its foot, so its landing is no new contact and nothing reports it. It
        /// is read from the part itself: stopped by more than a blow's worth of speed within one step, it has struck, under its
        /// centre of mass. (Lying along the ground, what counts is how hard its far end was stopped.)
        /// </summary>
        internal void FeelLanding(BakedBody body, float now)
        {
            if (body.radius <= building.crushAbove || now - body.born <= 0.3f || now - body.crackedAt <= Anew) return;
            if (groups.InOrder && ComesDownSoftly(body, now)) return;
            if (body.lastVelocity.y >= -1f) return;
            float stopped = (body.lastVelocity - body.rb.linearVelocity).magnitude - BakedBuilding.Pull * Time.fixedDeltaTime;
            if (stopped <= building.breakSpeed)
            {
                float turn = (body.lastSpin - body.rb.angularVelocity).magnitude * body.radius * 0.5f;
                if (turn <= building.breakSpeed || !PartShapes.LiesAlong(body, partShapes.BoxOf(body), out _)) return;
                stopped = turn;
            }
            Vector3 point = body.rb.ClosestPointOnBounds(body.rb.worldCenterOfMass + Vector3.down * FarBelow);
            if (IsNewBlow(body, point, stopped, now)) impacts.Add(new Impact(body, point, stopped, body.lastVelocity, body.lastVelocity));
        }

        // On a heap of slabs and walls a part is stopped over many steps, each of them no blow. It has struck all the same, as hard as
        // it was coming down.
        bool ComesDownSoftly(BakedBody body, float now)
        {
            float lost = body.peakFall + Mathf.Min(0f, body.rb.linearVelocity.y);
            if (body.peakFall <= building.breakSpeed || lost < body.peakFall * MostOfItsFall) return false;
            Vector3 point = body.rb.ClosestPointOnBounds(body.rb.worldCenterOfMass + Vector3.down * FarBelow);
            if (!IsNewBlow(body, point, lost, now)) return false;
            impacts.Add(new Impact(body, point, lost, Vector3.down * lost, Vector3.down));
            body.peakFall = 0f;
            return true;
        }

        // Struck along its whole length it breaks in several places along it, the more the harder: into parts about as long as it is thick.
        void CrackAcross(BakedBody body, Bounds box, int axis, float speed)
        {
            float length = box.size[axis], hard = Mathf.Clamp(speed / Mathf.Max(0.1f, 2f * building.breakSpeed), 0.5f, 1f);
            int into = Mathf.Clamp(Mathf.RoundToInt(length / Mathf.Max(1.5f, PartShapes.MiddleSide(box.size)) * hard), 2, MostAcross);
            cuts.Clear();
            for (int i = 1; i < into; i++) cuts.Add(box.min[axis] + length * (i + (cracks.Next() - 0.5f) * 0.5f) / into);
            connectivity.CutBetween(body, g =>
            {
                float at = partShapes.MiddleOf(body, g)[axis];
                int side = 0;
                foreach (float cut in cuts) if (at > cut) side++;
                return side;
            });
        }
    }
}
