// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// What strikes a baked building from the side, leans on it, or has come down on it. A push at a height turns every storey
    /// below it over: push times height above that storey. It moves the middle of the load away from the blow and puts weight
    /// on the columns at the far side, off those near it.
    /// </summary>
    sealed class BuildingPushes
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLevels levels;
        readonly PieceHeat heat;
        readonly BuildingBodies bodies;
        readonly BuildingSway sway;

        /// <summary>What one falling part pushes with (the building's space).</summary>
        internal sealed class Push
        {
            public BakedBody by;
            public int use;                     // (its body may be another part by now)
            public Vector3 at, force;           // where, and N, level
            public Vector3 blow;                // the share of it that was a blow: what only leans has given nothing up
            public Vector3 hit;                 // that blow as the columns feel it, N: over in the moment they take to give
            public Vector3 rest;                // what it leans with where it has come to rest
            public bool resting, whole;
            public float since;                 // when it first touched
            public Vector3 taken, takenAt;      // since the last step, N s, and where: times how much of it
            public float came;                  // how fast it came, level, m/s
            public bool struck;
            public bool touching;

            public bool Known => by && by.use == use;
            public bool Rests => touching && Known && by.active && (by.frozen || by.rb.IsSleeping());
        }

        const float Bears = 1.5f;               // s: so long what landed on it counts as a blow, after that as a load that lies there
        const float Weighty = 0.02f;            // of the building's mass
        const float Slight = 1e-3f;             // of its own weight: rubble that only lies against it does not count
        const float LeansWith = 0.4f;           // of its weight: no more than this a part pushes with that leans on a wall...
        const float StrikesWith = 0.75f;        // ...or this share of the momentum it came with, as it turns about its foot
        const float InEarnest = 0.25f;          // of the momentum it can give up, in one step
        const float StopsWithin = 0.42f;        // of BlowTime: a column does not wait until the whole building turns, it stops the blow or breaks
        const float Leaning = 0.5f;             // m/s: what meets it slower than this does not strike it
        const float Notable = 0.05f;            // m: the middle of the load moved so far away is worth another look...
        const float Eased = 0.25f;              // ...and so is this share of the push gone
        /// <summary>What pushes now.</summary>
        internal readonly List<Push> all = new();
        /// <summary>What pushes just now, kg, and at what height, and what the columns feel of it: what strikes it or leans on it, and its own storeys in an earthquake.</summary>
        internal readonly List<(float height, Vector2 push, Vector2 hit)> felt = new();
        /// <summary>Whether anything of that comes from outside.</summary>
        internal bool isStruck;
        float hitBefore;                        // the same as feltBefore, for the columns
        float feltBefore;                       // how far all of it moved the middle of the load when last looked at, m
        /// <summary>What has come down on it and still counts: the level it bears on, its weight, kg, and where.</summary>
        internal readonly List<(int level, float weight, Vector2 at)> landed = new();
        /// <summary>What was told to bear on it (see Press): where, how heavy, how it pushes, and until when.</summary>
        internal readonly List<(Vector3 point, float weight, Vector3 push, float until)> pressed = new();

        /// <summary>Initializes a new instance of the <see cref="BuildingPushes"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingPushes(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            levels = building.levels;
            heat = building.heat;
            bodies = building.bodies;
            sway = building.sway;
        }

        /// <summary>Whether a falling part is heavy enough to weigh on a building, and to push it.</summary>
        internal static bool Weighs(BakedBody body, BakedBuilding onto) => body.rb.mass > Weighty * onto.structure.totalMass;

        /// <summary>Something heavy has come down on it, or against it: for a second and a half that counts. (World space; kg, N.)</summary>
        internal void Press(Vector3 point, float weight, Vector3 push)
        {
            pressed.Add((transform.InverseTransformPoint(point), weight, transform.InverseTransformDirection(push), building.Clock + Bears));
            pieces.supportDirty = true;
        }

        /// <summary>A falling part strikes this building, or goes on leaning on it: called after every step for each thing it touches.</summary>
        internal void PushedBy(BakedBody body, Collision c)
        {
            if (building.pushShare <= 0f || c.contactCount == 0) return;
            Vector3 point = Vector3.zero, away = Vector3.zero;
            for (int i = 0; i < c.contactCount; i++) { var contact = c.GetContact(i); point += contact.point; away -= contact.normal; }
            // (Its sign hangs on which of the two the physics takes first. Contacts face the part, so the push is the other way.)
            Vector3 taken = transform.InverseTransformDirection(Vector3.Dot(c.impulse, away) < 0f ? -c.impulse : c.impulse);
            taken.y = 0f;
            float much = taken.magnitude;
            if (much < Slight * structure.totalMass * BakedBuilding.Pull * Time.fixedDeltaTime) return;
            Push push = all.Find(p => p.by == body && p.use == body.use);
            if (push == null)
            {
                push = new Push { by = body, use = body.use, since = building.Clock };
                all.Add(push);
            }
            push.struck |= c.relativeVelocity.sqrMagnitude > Leaning * Leaning;
            push.came = Mathf.Max(push.came, new Vector2(body.lastVelocity.x, body.lastVelocity.z).magnitude);
            push.taken += taken;
            push.takenAt += transform.InverseTransformPoint(point / c.contactCount) * much;
        }

        /// <summary>
        /// The share of its weight that a part puts on this building where it touches it, as on a slope: all of it on a roof, none
        /// against a wall. (All of it everywhere when pushes do not count.)
        /// </summary>
        internal float BearsDown(Collision c)
        {
            float up = Vector3.Dot(c.GetContact(0).normal, transform.up);
            return Mathf.Lerp(1f, up * up, building.pushShare);
        }

        /// <summary>Once a step. Returns whether the building is to be looked at again.</summary>
        internal bool Step()
        {
            if (all.Count == 0) return false;
            float keep = Mathf.Exp(-Time.fixedDeltaTime / building.BlowTime);
            float gone = Mathf.Exp(-Time.fixedDeltaTime / (building.BlowTime * StopsWithin));
            Vector3 turned = Vector3.zero, hits = Vector3.zero;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Push p = all[i];
                bool rests = p.Rests;
                if (rests) LeansOn(p, keep, gone);
                else PushesOn(p, keep, gone);
                p.resting = rests;
                float arm = (p.at.y - levels.foot) / (BakedBuilding.Pull * structure.totalMass);
                Vector3 turns = p.force * arm;
                if (turns.magnitude < 0.001f && !p.touching) { all.RemoveAt(i); continue; }
                turned += turns;
                hits += Felt(p) * arm;
            }

            float moves = turned.magnitude, shakes = hits.magnitude;
            if (!Differs(moves, feltBefore) && (!building.strain || !Differs(shakes, hitBefore))) return false;
            feltBefore = moves;
            hitBefore = shakes;
            return true;
        }

        // Whether the middle of the load has moved so much further, or come back so far, that the building is worth another look.
        static bool Differs(float moved, float before) => moved >= before + Notable || moved <= before * (1f - Eased);

        // What has come to rest against the building is not touched by the physics any more, but leans on it as it did.
        void LeansOn(Push p, float keep, float gone)
        {
            if (!p.resting) p.rest = RestsWith(p);
            p.force = Vector3.Lerp(p.rest, p.force, keep);
            p.blow *= keep;
            p.hit *= gone;
        }

        // What it gave in the last step comes on top of what is left of its push from before.
        void PushesOn(Push p, float keep, float gone)
        {
            Vector3 fresh = p.taken * ((1f - keep) / Time.fixedDeltaTime);
            float much = p.taken.magnitude, was = p.force.magnitude * keep, add = fresh.magnitude;
            if (much > 0f) p.at = (p.at * was + p.takenAt / much * add) / (was + add);
            // (Wedged in between two buildings the physics presses it far harder against both than it could by itself.)
            float most = p.Known ? p.by.Mass * Mathf.Max(LeansWith * BakedBuilding.Pull, StrikesWith * p.came / building.BlowTime) : float.MaxValue;
            p.force = Vector3.ClampMagnitude(p.force * keep + fresh, most);
            p.blow = Vector3.ClampMagnitude(p.blow * keep + (p.struck ? fresh : Vector3.zero), most);
            // (No more than the momentum it can have given up.)
            float momentum = p.Known ? p.by.Mass * StrikesWith * p.came : 0f;
            Vector3 fast = p.struck ? p.taken * ((1f - gone) / Time.fixedDeltaTime) : Vector3.zero;
            p.hit = Vector3.ClampMagnitude(p.hit * gone + fast, momentum / (building.BlowTime * StopsWithin));
            if (p.struck && !p.whole && p.Known) CountInFull(p, momentum);
            p.struck = false;
            p.touching = much > 0f;
            p.taken = p.takenAt = Vector3.zero;
        }

        // The physics spreads a blow over several steps, or lets the part slip off: one that begins in earnest counts in full.
        void CountInFull(Push p, float momentum)
        {
            Vector3 full = p.taken.normalized * momentum;
            float much = p.taken.magnitude, most = full.magnitude;
            if (much <= InEarnest * most) return;
            p.whole = true;
            p.hit = full / (building.BlowTime * StopsWithin);
            if (much >= most) return;
            Vector3 rest = (full - p.taken) / building.BlowTime;
            p.force += rest;
            p.blow += rest;
        }

        /// <summary>What the columns feel of a push: what leans, or the blow while they stop it.</summary>
        internal static Vector3 Felt(Push p) => p.hit.sqrMagnitude > p.blow.sqrMagnitude ? p.force - p.blow + p.hit : p.force;

        // What leans on a building where it has come to rest: its weight times how far its middle lies past its foot, over how
        // high it leans. The physics no longer tells, and the last it told was still the end of the blow.
        Vector3 RestsWith(Push p)
        {
            if (p.force.sqrMagnitude < 1f) return p.force;
            Vector3 way = p.force.normalized, foot = Vector3.zero;
            var t = p.by.transform;
            float low = float.MaxValue;
            for (int i = 0; i < p.by.boxesUsed; i++)
            {
                var box = p.by.boxes[i];
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = transform.InverseTransformPoint(t.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, Geometry.Corner(c))));
                    if (corner.y >= low) continue;
                    low = corner.y;
                    foot = corner;
                }
            }
            if (low >= p.at.y - 1f) return p.force;
            float past = Vector3.Dot(transform.InverseTransformPoint(p.by.rb.worldCenterOfMass) - foot, way);
            return way * (p.by.Mass * BakedBuilding.Pull * Mathf.Clamp(past / (p.at.y - low), 0f, LeansWith));
        }

        /// <summary>Whether a part still pushes some building in earnest: until what it struck has come to rest too, or has given way.</summary>
        internal static bool StillPushes(BakedBody body)
        {
            foreach (var other in BakedBuilding.All)
                foreach (Push p in other.pushes.all)
                    if (p.by == body && p.use == body.use && (other.Clock - p.since < 3f * other.BlowTime || (p.touching && other.strains.overloaded.Count > 0))) return true;
            return false;
        }

        // Everything that pushes just now.
        void GatherPushes()
        {
            felt.Clear();
            GatherStruck();
            isStruck = felt.Count > 0;
            sway.PushWith(felt);
        }

        // Falling parts, and what the game itself has put on it.
        void GatherStruck()
        {
            if (building.pushShare <= 0f || (all.Count == 0 && pressed.Count == 0)) return;
            // (What no longer stands is not pushed: the part of the building that was struck may be gone by now.)
            int top = levels.mass.Length - 1;
            while (top > 0 && levels.mass[top] <= 0f) top--;
            float highest = levels.foot + (top + 2) * building.levelHeight, share = building.pushShare / BakedBuilding.Pull;
            foreach (Push p in all) if (p.at.y < highest)
            {
                Vector3 hit = Felt(p);
                felt.Add((p.at.y, new Vector2(p.force.x, p.force.z) * share, new Vector2(hit.x, hit.z) * share));
            }
            foreach (var p in pressed) if (p.push != Vector3.zero && p.point.y < highest)
            {
                Vector2 push = new Vector2(p.push.x, p.push.z) * share;
                felt.Add((p.point.y, push, push));
            }
        }

        /// <summary>How hard all pushes turn over what stands above a height, kg m.</summary>
        internal Vector2 TurnedOver(float height, bool columns = false)
        {
            Vector2 turned = Vector2.zero;
            foreach (var (at, push, hit) in felt) if (at > height) turned += (columns ? hit : push) * (at - height);
            return turned;
        }

        /// <summary>Nothing pushes or bears on it any more.</summary>
        internal void Forget()
        {
            all.Clear(); felt.Clear();
            landed.Clear(); pressed.Clear();
            isStruck = false;
            feltBefore = hitBefore = 0f;
        }

        /// <summary>Returns whether anything came down just now (and not only lies there).</summary>
        internal bool GatherLanded()
        {
            int highest = levels.across.Length - 1;
            // What has just come down on the stump weighs on the storeys under it, and more than its weight
            // while it is being stopped: that is what carries a collapse on down a tower.
            landed.Clear();
            bool fresh = false;
            float nowTime = building.Clock;
            foreach (var body in bodies.all)
            {
                if (!body.active || (nowTime - body.landedOnOwn > Bears && !building.strain && heat.of == null)) continue;
                Vector3 com = transform.InverseTransformPoint(body.rb.worldCenterOfMass);
                int level = Mathf.Clamp(Mathf.FloorToInt((com.y - body.radius * 0.5f - levels.foot) / building.levelHeight), 0, highest);
                bool still = nowTime - body.landedOnOwn > Bears;
                // With strain on, or on stumps that are losing their strength to a heat, a big part that lies on the stump goes on weighing on it.
                if (still && (body.landedOnOwn < 0f || body.rb.mass < BuildingBodies.LiesHeavy || level < 1
                    || !structure.bounds.Contains(new Vector3(com.x, structure.bounds.center.y, com.z)))) continue;
                landed.Add((level, still ? body.rb.mass : body.rb.mass * (1f + Mathf.Clamp(body.peakFall / BakedBody.SlamsAt, 0f, BakedBody.MostSlam)), new Vector2(com.x, com.z)));
                fresh |= !still;
            }
            for (int i = pressed.Count - 1; i >= 0; i--)
            {
                if (nowTime > pressed[i].until) { pressed.RemoveAt(i); continue; }
                int level = Mathf.Clamp(Mathf.FloorToInt((pressed[i].point.y - 0.5f - levels.foot) / building.levelHeight), 0, highest);
                landed.Add((level, pressed[i].weight, new Vector2(pressed[i].point.x, pressed[i].point.z)));
                fresh = true;
            }
            GatherPushes();
            return fresh;
        }

        /// <summary>
        /// What stands fast stops a falling part dead. Now that it goes too, both go on together: the part has back what was not
        /// needed to set so much in motion. Returns how hard all that would have turned the building over, N m s.
        /// </summary>
        internal float GiveBack(float mass, float height, Vector3 way)
        {
            float back = 0f;
            foreach (Push p in all)
            {
                if (!p.by || !p.by.active || p.by.use != p.use || p.by.frozen || p.blow == Vector3.zero) continue;
                Vector3 momentum = p.blow * (building.pushShare * building.BlowTime * p.by.rb.mass / (p.by.rb.mass + mass));
                p.by.rb.AddForceAtPosition(transform.TransformDirection(momentum), transform.TransformPoint(p.at), ForceMode.Impulse);
                back += Vector3.Dot(momentum, way) * Mathf.Max(0f, p.at.y - height);
            }
            // (The blow is spent: what still stands does not get it a second time.)
            foreach (Push p in all) { p.force -= p.blow; p.blow = p.hit = Vector3.zero; }
            return back;
        }
    }
}
