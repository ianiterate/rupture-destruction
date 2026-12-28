// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>Parts of a baked building that have come to rest: whether each lies firmly, and how it comes down when it does not.</summary>
    sealed class ProppedParts
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PartShapes partShapes;
        readonly BuildingDebris debris;
        readonly Connectivity connectivity;
        readonly PieceReach reached;
        readonly GivingWay givingWay;
        readonly PartRests rests;
        readonly PartWeights weights;
        readonly PartGroups groups;

        const float Slow = 0.5f;                // m/s and rad/s: a part that moves no faster has as good as come to rest
        const float LooksAfter = 0.12f;         // s, that it has been so slow
        const float BlockLooksAfter = 0.25f;    // ...a block of storeys that still stands as it came down
        const float MoreThanAFloor = 1f;       // m
        const float TallForItsWidth = 1.5f;          // times its own shortest side
        /// <summary>Parts that came to rest where they cannot stay.</summary>
        internal readonly List<BakedBody> all = new();
        readonly List<float> propsAlong = new();   // where along its length it rests

        /// <summary>Initializes a new instance of the <see cref="ProppedParts"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal ProppedParts(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            partShapes = building.partShapes;
            debris = building.debris;
            connectivity = building.connectivity;
            reached = building.reached;
            givingWay = building.givingWay;
            rests = building.rests;
            weights = building.weights;
            groups = building.groups;
        }

        /// <summary>There are none.</summary>
        internal void Forget() => all.Clear();

        /// <summary>
        /// Whether a part has as good as come to rest and cannot stay as it is. It does not first lie still for as long as rubble
        /// that is to be frozen. (One still upright on the foot it came loose on may only just have begun to go over: it is given
        /// its time.)
        /// </summary>
        internal bool CannotStay(BakedBody body, float now)
        {
            if (!HasComeToRest(body, now) || !weights.HasItsTurn(body)) return false;
            // (At rest, leaning or not, it is not going over any more.)
            if (weights.RestsOnTooLittle(body)) { weights.sinking.Add(body); return false; }
            if (body.elements.Count + body.pieces.Count <= 1 || body.radius <= 2f || !StandsTall(body)) { body.firm = true; return false; }
            if (BuildingPushes.StillPushes(body)) return false;   // (it leans on another building, and one of the two may yet give way)
            body.firm = LiesFirmly(body);
            return !body.firm;
        }

        // Whether a part that is not known to lie firmly has been slow for long enough to be looked at.
        bool HasComeToRest(BakedBody body, float now)
        {
            bool beginning = partShapes.StillUpright(body);
            if (!GoesSlow(body, now, beginning ? Mathf.Min(Slow, building.stillSpeed) : Slow) || body.firm || now < body.nextLetDown || body.pushers > 0) return false;
            float rested = now - body.slowSince;
            if (!beginning) return rested >= LooksAfter;
            // (A block of storeys that has sat down on what is left of the one it lost does not go over like a tower: it only stands there.)
            if (PartShapes.IsBlock(partShapes.BoxOf(body).size)) return rested >= BlockLooksAfter;
            return rested >= building.freezeAfterStill && now - body.born >= building.freezeAfterLife;
        }

        // Whether a part goes no faster than this, and no faster than it did. Keeps since when.
        static bool GoesSlow(BakedBody body, float now, float most)
        {
            float speed = Mathf.Max(body.rb.linearVelocity.magnitude, body.rb.angularVelocity.magnitude);
            if (speed > most) { body.slowSince = -1f; body.firm = false; return false; }
            if (body.slowSince < 0f || speed > body.slowSpeed + 0.05f) { body.slowSince = now; body.slowSpeed = speed; return false; }
            body.slowSpeed = Mathf.Min(body.slowSpeed, speed);
            return true;
        }

        /// <summary>Whether a part stands so tall where it rests that it has to lie firmly to stay (see <see cref="BakedBuilding.proppedAbove"/>). A storey does that is more than its floor alone.</summary>
        internal bool StandsTall(BakedBody body)
        {
            float height = partShapes.RestHeight(body);
            return height > building.proppedAbove || (height > MoreThanAFloor && StandsInStoreys(body));
        }

        /// <summary>
        /// Whether a part is one or more storeys that still stand upright. Broken from large to small those do not stay: the lowest
        /// gives way, and then the next.
        /// </summary>
        internal bool StandsInStoreys(BakedBody body) =>
            groups.InOrder && body.radius > building.crushAbove && Vector3.Angle(body.transform.up, building.transform.up) < PartShapes.LeansAway && groups.NextOf(body) != PartGroups.Elements;

        // It lies firmly when its middle is well over what it rests on, and it is not a tall thing for how thin it is: that only
        // stands or leans there. A thick part may lie as high as it is thick.
        bool LiesFirmly(BakedBody body)
        {
            var box = partShapes.BoxOf(body);
            rests.FindRests(body);
            // (Broken from large to small, nothing that came down ends as a block of several storeys.)
            if (StandsInStoreys(body)) return false;
            float thin = Mathf.Min(box.size.x, box.size.y, box.size.z), tall = PartShapes.HeightOf(body, box);
            if (tall > TallForItsWidth * thin && !(rests.restShare >= PartRests.RestsAlong && PartShapes.LiesAlong(body, box, out _))) return false;
            return rests.restPoints.Count < 3 || rests.OverItsRests(body.rb.worldCenterOfMass);
        }

        /// <summary>
        /// What nothing holds up gives way as an overloaded thing does: first where it carries most, and what is left of it falls,
        /// breaks where it lands, or gives way in its turn a moment later. Never everywhere at once.
        /// </summary>
        internal void LetDown(BakedBody body)
        {
            if (!body.active) return;
            float now = building.Clock;
            if (building.burstAtRest) { LetGo(body); return; }
            body.onFoot = false;
            body.slowSince = -1f;
            var box = partShapes.BoxOf(body);
            int axis = PartShapes.LongestAxis(box.size);
            Vector3 along = Vector3.zero;
            along[axis] = 1f;
            float low = float.MaxValue, high = float.MinValue;
            foreach (var at in rests.restPoints) { float a = body.transform.InverseTransformPoint(at)[axis]; low = Mathf.Min(low, a); high = Mathf.Max(high, a); }
            if (StandsInStoreys(body)) { reached.all.Clear(); groups.AddLowestStorey(body, reached.all); GiveWay(body, now); return; }
            bool upright = Mathf.Abs(body.transform.TransformDirection(along).y) > 0.85f;
            // It stands on its own foot, or on its whole length, or is no beam but a block of storeys: then it is the lowest of it
            // that carries most.
            if (upright || PartShapes.IsBlock(box.size) || high - low > 0.7f * box.size[axis])
            {
                Vector3 up = body.transform.InverseTransformDirection(Vector3.up);
                float tall = PartShapes.HeightOf(body, box);
                reached.all.Clear();
                reached.Underside(body, up, partShapes.Underside(body, up) + Mathf.Clamp(tall * 0.2f, 0.5f, 3f));
                // (A block that leans has more of that storey on its high side than so far up from its lowest corner.)
                if (PartShapes.IsBlock(box.size) && partShapes.Leans(body) < PartShapes.LeansAway) reached.WholeLevels(body);
                GiveWay(body, now);
                return;
            }
            float where = CarriesMost(box.min[axis], box.max[axis], axis, body);
            int before = bodies.all.Count;
            connectivity.CutBetween(body, g => partShapes.MiddleOf(body, g)[axis] > where ? 1 : 0);
            body.nextLetDown = now + PartWeights.NextAfter;
            Vector3 broke = body.transform.TransformPoint(box.center + along * (where - box.center[axis]));
            int element = partShapes.AnElementOf(body);
            connectivity.Resplit(body);
            for (int i = before; i < bodies.all.Count; i++) bodies.all[i].nextLetDown = now + PartWeights.NextAfter * 2f;
            debris.Crunch(broke, Vector3.down, element, building.crunch, 0f);
        }

        // What is in `reached` goes, from where the part rests.
        void GiveWay(BakedBody body, float now)
        {
            float seconds = Mathf.Max(0.3f, building.giveWayTime);
            body.nextLetDown = now + seconds + PartWeights.NextAfter;
            givingWay.GiveWay(reached.all, body.transform.InverseTransformPoint(rests.restPoints.Count > 0 ? rests.restPoints[0] : body.rb.worldCenterOfMass),
                Vector3.zero, true, seconds, Vector3.down * 1.5f);
        }

        // Where along its length a part is bent most: over a support that much of it sticks out past, or in the middle of its
        // widest span. Never so near an end that hardly anything would come off.
        float CarriesMost(float start, float end, int axis, BakedBody body)
        {
            propsAlong.Clear();
            foreach (var at in rests.restPoints) propsAlong.Add(Mathf.Clamp(body.transform.InverseTransformPoint(at)[axis], start, end));
            propsAlong.Sort();
            float length = end - start;
            return BetweenElements(Mathf.Clamp(MostBentAt(start, end), start + length * 0.3f, end - length * 0.3f), axis, body);
        }

        // (By where it rests, in `propsAlong`.)
        float MostBentAt(float start, float end)
        {
            float most = 0f, where = (start + end) * 0.5f;
            void Bent(float how, float at) { if (how > most) { most = how; where = at; } }
            if (propsAlong.Count == 0) return where;
            float left = propsAlong[0] - start, right = end - propsAlong[^1];
            Bent(left * left * 0.5f, propsAlong[0]);
            Bent(right * right * 0.5f, propsAlong[^1]);
            for (int i = 1; i < propsAlong.Count; i++) { float span = propsAlong[i] - propsAlong[i - 1]; Bent(span * span * 0.125f, (propsAlong[i] + propsAlong[i - 1]) * 0.5f); }
            return where;
        }

        // The same place, or where the part does come in two if a cut there would leave all its elements on one side.
        float BetweenElements(float where, int axis, BakedBody body)
        {
            float below = float.MinValue, above = float.MaxValue;
            void Look(float at) { if (at <= where) below = Mathf.Max(below, at); else above = Mathf.Min(above, at); }
            foreach (int m in body.elements) Look(structure.elements[m].bounds.center[axis]);
            foreach (int g in body.pieces) Look(pieces.centre[g][axis]);
            if (below > float.MinValue && above < float.MaxValue) return where;
            // All of it on one side: the half of it that is nearest goes over.
            float only = below > float.MinValue ? below : above, other = only;
            foreach (int m in body.elements)
            {
                float at = structure.elements[m].bounds.center[axis];
                if (Mathf.Abs(at - only) > 0.01f && (Mathf.Approximately(other, only) || Mathf.Abs(at - only) < Mathf.Abs(other - only))) other = at;
            }

            return (only + other) * 0.5f;
        }

        // Every joint between two elements of a part gives way at once: each element goes on by itself (see burstAtRest).
        void LetGo(BakedBody body)
        {
            connectivity.CutBetween(body, g => pieces.elementOf[g]);
            connectivity.Resplit(body);
        }
    }
}
