// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What a big part comes to rest on is weighed against it: a few loose pieces, or the stumps of a wall, do not carry the
    /// rest of a house. What carries too much is crushed, and the part comes down on what is under that.
    /// </summary>
    sealed class PartWeights
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingLevels levels;
        readonly PieceStrength strength;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly PartShapes partShapes;
        readonly PieceBreaker breaker;
        readonly PartRests rests;

        const float TooSmallToWeigh = 2f;     // m, radius: smaller parts lie on whatever they lie on
        const float Falling = 1f;             // m/s
        const float WeighedAfter = 0.24f;     // s, that something has borne it, and between one look and the next
        const float RockedBack = 0.15f;       // degrees
        const float FeelsUnder = 0.08f;       // m
        /// <summary>s, between one break and the next of a part that comes down.</summary>
        internal const float NextAfter = 0.12f;
        const int MostUnder = 6;              // parts on top of each other
        const int TurnsInAStep = 6;

        // What one building has under a part: loose bodies, and pieces that stand.
        sealed class Holding
        {
            public readonly List<BakedBody> loose = new();
            public readonly HashSet<Collider> standing = new();
        }

        static Collider[] nearby = new Collider[256];
        static readonly List<BakedBody> pile = new();
        readonly List<int> stumps = new();
        /// <summary>The parts that lie on too little to carry them.</summary>
        internal readonly List<BakedBody> sinking = new();
        float[] builtToCarry;   // per piece, once asked for
        int turns, waiting;     // how many were weighed in this step, and how many could not be
        int waited;             // ...and in the one before

        /// <summary>Initializes a new instance of the <see cref="PartWeights"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartWeights(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            levels = building.levels;
            strength = building.strength;
            sections = building.sections;
            bodies = building.bodies;
            partShapes = building.partShapes;
            breaker = building.breaker;
            rests = building.rests;
        }

        /// <summary>Whether a part is large and heavy enough to be weighed against what it lies on.</summary>
        internal bool IsWeighed(BakedBody body) => building.rubbleCarries > 0f && body.radius > TooSmallToWeigh && body.rb.mass >= BuildingBodies.LiesHeavy;

        // (Broken from large to small there are many single floors and walls on a heap: each lies on whatever it lies on.)
        bool MayBeTooHeavy(BakedBody body) => IsWeighed(body) && !(building.groups.InOrder && body.IsLoneElement);

        /// <summary>Whether a part at rest lies on what cannot carry it.</summary>
        internal bool RestsOnTooLittle(BakedBody body) => MayBeTooHeavy(body) && TooHeavy(body);

        /// <summary>A new step: a few parts can be weighed again.</summary>
        internal void NextStep()
        {
            waited = waiting;
            turns = waiting = 0;
        }

        /// <summary>
        /// Whether a part can be weighed in this step. Broken from large to small a heap has a hundred large parts, and a jolt has
        /// them all looked at at once: then a few go each step, and the rest wait for theirs.
        /// </summary>
        internal bool HasItsTurn(BakedBody body)
        {
            if (!building.groups.InOrder || !MayBeTooHeavy(body)) return true;
            if (turns >= TurnsInAStep) { waiting++; return false; }
            turns++;
            return true;
        }

        /// <summary>Whether something bears a part that cannot. (What nothing bears is faster than this within a moment.)</summary>
        internal bool LiesOnTooLittle(BakedBody body, float now)
        {
            if (!MayBeTooHeavy(body)) return false;
            if (body.rb.linearVelocity.sqrMagnitude > Falling * Falling) { body.borneSince = -1f; return false; }
            if (body.borneSince < 0f) { body.borneSince = now; return false; }
            if (body.firm || now - body.borneSince < WeighedAfter || now < body.nextWeighed) return false;
            if (!HasItsTurn(body)) return false;
            // (Not before those that wait have had their turn.)
            body.nextWeighed = now + WeighedAfter + waited / TurnsInAStep * Time.fixedDeltaTime;
            return !(partShapes.StillUpright(body) && MayGoOver(body)) && TooHeavy(body);
        }

        // Its middle is not over what it stands on, and it has not rocked back: what goes over only leans further.
        bool MayGoOver(BakedBody body)
        {
            if (partShapes.Leans(body) < body.leaned - RockedBack) return false;
            rests.FindRests(body);
            return rests.restPoints.Count < 3 || !rests.OverItsRests(body.rb.worldCenterOfMass);
        }

        /// <summary>Whether what is under a part cannot carry it. With `crush`, that gives way.</summary>
        internal bool TooHeavy(BakedBody body, bool crush = false)
        {
            using var perf = RupturePerf.Measure("Baked.Weigh");
            pile.Clear();
            pile.Add(body);
            float weight = body.rb.mass;
            // Down through the big parts it lies on, each with the weight of those above it, to the first that lies on too little.
            for (int i = 0; i < pile.Count && i < MostUnder; i++)
            {
                var part = pile[i];
                if (i > 0) weight += part.rb.mass;
                if (part.building.rests.LiesOnGround(part)) return false;
                var bearers = FindUnder(part);
                if (bearers.Count == 0) return false;
                if (weight > Carry(bearers, out var next))
                {
                    if (crush) foreach (var (owner, has) in bearers) owner.weights.CrushUnder(has);
                    return true;
                }
                if (next != null) pile.Add(next);
            }
            return false;
        }

        // What all that is under a part can carry, kg, and the heaviest big part among it that has not been looked at yet.
        float Carry(List<(BakedBuilding owner, Holding has)> bearers, out BakedBody next)
        {
            float carries = 0f;
            next = null;
            foreach (var (owner, has) in bearers)
            {
                foreach (var one in has.loose)
                {
                    carries += one.rb.mass * building.rubbleCarries;
                    if (IsWeighed(one) && !pile.Contains(one) && (next == null || one.rb.mass > next.rb.mass)) next = one;
                }

                carries += owner.weights.StumpsCarry(has.standing);
            }

            return carries;
        }

        // Everything of a baked building that touches a part from below, building by building in their fixed order.
        static List<(BakedBuilding owner, Holding has)> FindUnder(BakedBody part)
        {
            var found = new List<(BakedBuilding owner, Holding has)>();
            for (int i = 0; i < part.boxesUsed; i++) FeelUnder(part, part.boxes[i], found);
            for (int i = 0; i < part.hullsUsed; i++) FeelUnder(part, part.hulls[i], found);
            found.Sort((a, b) => ((ITakesTurns)a.owner).Place.CompareTo(((ITakesTurns)b.owner).Place));
            foreach (var (_, has) in found) has.loose.Sort((a, b) => a.id.CompareTo(b.id));
            return found;
        }

        // The same for one collider of it.
        static void FeelUnder(BakedBody part, Collider mine, List<(BakedBuilding owner, Holding has)> found)
        {
            Bounds box = mine.bounds;
            int n = RuptureWorld.Physics.AllInBox(box.center + Vector3.down * FeelsUnder, box.extents, Quaternion.identity, ref nearby);
            for (int i = 0; i < n; i++)
            {
                var other = nearby[i];
                if (other.attachedRigidbody == part.rb || other.bounds.center.y > box.center.y) continue;
                var owner = BakedBuilding.Of(other);
                if (!owner || !LiesOn(mine, other)) continue;
                int at = found.FindIndex(f => f.owner == owner);
                if (at < 0) { at = found.Count; found.Add((owner, new Holding())); }
                Holding has = found[at].has;
                var body = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<BakedBody>() : null;
                if (!body) has.standing.Add(other);
                else if (!has.loose.Contains(body)) has.loose.Add(body);
            }
        }

        static bool LiesOn(Collider mine, Collider other)
        {
            var t = mine.transform;
            return Physics.ComputePenetration(mine, t.position + Vector3.down * FeelsUnder, t.rotation,
                other, other.transform.position, other.transform.rotation, out var way, out _) && way.y >= 0.3f;
        }

        // The standing pieces those colliders are of, into `stumps`.
        void FindStumps(HashSet<Collider> touched)
        {
            stumps.Clear();
            if (touched.Count == 0) return;
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                bool whole = pieces.elementState[m] == ElementStanding;
                if (whole && !touched.Contains(sections.elementBox[m])) continue;
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++)
                    if (pieces.state[g] == Standing && (whole || touched.Contains(sections.pieceCollider[g]))) stumps.Add(g);
            }
        }

        // What standing pieces can carry, kg.
        float StumpsCarry(HashSet<Collider> touched)
        {
            FindStumps(touched);
            float sum = 0f;
            foreach (int g in stumps) sum += BuiltToCarry(g) * building.safety * strength.Of(g);
            return sum;
        }

        // What a piece carried in the whole building, kg: of all that stood above it, its share of the joints at its height.
        float BuiltToCarry(int g)
        {
            builtToCarry ??= new float[structure.pieceCount];
            if (builtToCarry[g] > 0f) return builtToCarry[g];
            float height = pieces.centre[g].y, above = 0f, all = 0f, own = 0f;
            for (int o = 0; o < pieces.centre.Length; o++) if (pieces.centre[o].y > height) above += pieces.mass[o];
            for (int i = 0; i < links.a.Length; i++)
            {
                if (pieces.centre[links.a[i]].y > height == pieces.centre[links.b[i]].y > height) continue;
                all += links.crush[i];
                if (links.a[i] == g || links.b[i] == g) own += links.crush[i];
            }
            return builtToCarry[g] = Mathf.Max(1f, own / Mathf.Max(1f, all) * above);
        }

        // ...and what is under them of the same storey: a stump goes as a whole, not a slice of it at a time.
        void GoDown()
        {
            var seen = new HashSet<int>(stumps);
            for (int i = 0; i < stumps.Count; i++)
            {
                int g = stumps[i];
                for (int l = links.start[g]; l < links.start[g + 1]; l++)
                {
                    int o = links.other[l];
                    if (pieces.state[o] == Standing && levels.of[o] == levels.of[g] && pieces.centre[o].y < pieces.centre[g].y && seen.Add(o)) stumps.Add(o);
                }
            }
        }

        // It is ground small: left as it is, it would only be squeezed out and lie under the part again.
        void CrushUnder(Holding has)
        {
            FindStumps(has.standing);
            GoDown();
            var crushedNow = new List<int>(stumps);
            foreach (var body in has.loose) bodies.AddPieces(body, crushedNow);
            if (crushedNow.Count == 0) return;
            crushedNow.Sort();
            Vector3 middle = Vector3.zero;
            foreach (int g in crushedNow)
                middle += pieces.state[g] == Standing ? transform.TransformPoint(pieces.centre[g]) : bodies.all[pieces.state[g]].transform.TransformPoint(pieces.centre[g]);
            Vector3 at = middle / crushedNow.Count;
            breaker.Loosen(crushedNow, at, new Loosening { velocity = Vector3.down, outward = 1.2f, allDebris = true }, Vector3.down, building.crunch);
        }

        /// <summary>What was under a part has given way: it falls on, and is looked at again where it comes to rest.</summary>
        internal void SinkOn(BakedBody body)
        {
            if (!body.active || !TooHeavy(body, crush: true) || !body.active) return;
            body.slowSince = body.borneSince = -1f;
            body.leaned = partShapes.Leans(body);   // (it may go over now)
            body.nextLetDown = building.Clock + NextAfter;
            body.rb.WakeUp();
        }
    }
}
