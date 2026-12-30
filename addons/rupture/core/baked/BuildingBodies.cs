// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>The loose parts of a baked building: each a body, with the pieces that ride on it.</summary>
    sealed class BuildingBodies
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        /// <summary>Every body made so far, by its number. One that carries nothing now waits to be used again.</summary>
        internal readonly List<BakedBody> all = new();
        /// <summary>The mass of each, kg, by the same number; one that waits weighs more than anything. (Side by side: at the limit all of them are looked at for every new one.)</summary>
        internal float[] weights = new float[64];
        readonly Stack<BakedBody> spare = new();
        /// <summary>Pieces a striker has just freed do not collide with it for a moment (see BuildingStrikes).</summary>
        internal readonly List<(Collider piece, Collider striker, float until)> spared = new();
        static readonly List<Collider> strikerColliders = new();
        const float Within = 0.97f;     // of its size: the box of an element or a section does not touch its neighbours'
        const float LongAgo = -10f;     // s: before the building was there

        /// <summary>Rubble lighter than this, kg, is not weighed and pushes nothing.</summary>
        internal const float LiesHeavy = 2000f;
        readonly Dictionary<int, Bounds> sectionBox = new();
        readonly Dictionary<int, Bounds> hanging = new();   // by element: round its loose pieces that reach past where the part is filled
        readonly PartOutline outline;
        /// <summary>Which use of which body ended in the rubble field since a recording began.</summary>
        internal readonly HashSet<(BakedBody body, int use)> merged = new();
        /// <summary>How long all of the building has been out of view, s: what comes loose then has been so too.</summary>
        internal float outFor;

        /// <summary>Initializes a new instance of the <see cref="BuildingBodies"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingBodies(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            outline = new PartOutline(building);
        }

        /// <summary>How many there are of those (for the tests).</summary>
        internal int MergedUses => merged.Count;

        /// <summary>A body from the pool, placed and woken, or null at the cap.</summary>
        /// <param name="position">Where it starts.</param>
        /// <param name="rotation">How it starts turned.</param>
        /// <param name="must">A big part: it gets a body even past the cap (the cap is for rubble, a falling storey is the collapse itself).</param>
        internal BakedBody Spawn(Vector3 position, Quaternion rotation, bool must = false)
        {
            using var perf = RupturePerf.Measure("Baked.Spawn");
            return BodyBudget.HasRoom(must) ? PutBack(position, rotation) : null;
        }

        /// <summary>The same whatever the cap: for one that does not move, and is frozen at once.</summary>
        internal BakedBody PutBack(Vector3 position, Quaternion rotation)
        {
            BakedBody body;
            if (spare.Count > 0) body = spare.Pop();
            else
            {
                var go = new GameObject("Baked Body") { layer = building.layer };
                go.transform.SetParent(transform.parent, false);
                RuptureWorld.Adopt(go);
                body = go.AddComponent<BakedBody>();
                body.building = building;
                body.id = all.Count;
                body.rb = go.AddComponent<Rigidbody>();
                body.rb.interpolation = RigidbodyInterpolation.Interpolate;
                // A part that starts touching what it broke from is eased apart, not thrown.
                body.rb.maxDepenetrationVelocity = 1.5f;
                body.left = new LeftBody(body);
                all.Add(body);
                if (all.Count > weights.Length) System.Array.Resize(ref weights, all.Count * 2);
                weights[body.id] = float.PositiveInfinity;
            }
            body.transform.SetPositionAndRotation(position, rotation);
            body.gameObject.SetActive(true);
            body.active = true;
            body.use++;
            body.frozen = body.asMerged = false;
            body.rb.isKinematic = false;
            // A body from the pool still has the pose it was parked with until physics next runs: tell the Rigidbody too,
            // or its centre of mass (and any velocity worked out from it) is read from where it lay before.
            body.rb.position = position; body.rb.rotation = rotation;
            body.seams.Clear(); body.seamsFound = false; body.shedUntil = building.Clock + building.shedFor; body.nextShed = 0f;
            body.lastVelocity = body.lastSpin = Vector3.zero;
            body.onFoot = body.firm = false;
            body.falling = body.fallen = 0f;
            body.slowSince = -1f;
            body.nextLetDown = body.nextWeighed = 0f;
            body.borneSince = -1f;
            body.knockedAt = LongAgo;
            body.pushers = 0;
            body.mergeAgain = 0f;
            body.left.Renew(outFor);
            body.born = building.Clock; body.quietSince = -1f; body.crackedAt = LongAgo; body.peakFall = 0f; body.landedOnOwn = LongAgo;
            body.rb.linearVelocity = Vector3.zero; body.rb.angularVelocity = Vector3.zero;
            BodyBudget.Comes();
            return body;
        }

        /// <summary>A body that carries nothing any more waits to be used again.</summary>
        internal void Release(BakedBody body)
        {
            if (!body.active) return;
            body.active = false;
            weights[body.id] = float.PositiveInfinity;
            body.elements.Clear(); body.pieces.Clear();
            body.gameObject.SetActive(false);
            spare.Push(body);
            BodyBudget.Goes(body.frozen);
            body.frozen = body.left.held = false; body.leavesSince = body.smallSince = -1f; body.shrunk = 0f; body.letDownAt = Vector3.positiveInfinity;
            body.batch = null;
            if (body.lean) { body.lean.body = null; Object.Destroy(body.lean); body.lean = null; }
            body.seams.Clear(); body.seamsFound = false;
        }

        /// <summary>A part stays where it lies, and costs no physics. Returns whether it does: what is gone or lies frozen already is not counted again.</summary>
        internal static bool Freeze(BakedBody body, float now)
        {
            if (!body.active || body.frozen) return false;
            body.rb.isKinematic = true;
            body.frozen = true;
            body.frozenAt = now;
            body.LiesAnew();
            BodyBudget.Stops();
            return true;
        }

        /// <summary>All of them go, loose or settled, and any on their way into the rubble field.</summary>
        internal void Forget()
        {
            foreach (var b in all)
            {
                if (!b) continue;
                b.batch?.Cancel();
                if (b.active) BodyBudget.Goes(b.frozen);
                b.active = false; b.batch = null;
                b.gameObject.SetActive(false);   // gone from the scene now, not at the end of the frame
                Object.Destroy(b.gameObject);
            }
            all.Clear(); spare.Clear(); spared.Clear();
        }

        /// <summary>The building goes, and its bodies go with it.</summary>
        internal void DestroyAll()
        {
            foreach (var b in all)
            {
                if (!b) continue;
                if (b.active) BodyBudget.Goes(b.frozen);
                b.active = false;       // (Rubble field batches that are still under way ask, and would count it again.)
                Object.Destroy(b.gameObject);
            }
        }

        // Into the box of its section, as far as the part is filled there.
        void AddToSection(int section, Bounds box)
        {
            if (outline.Within(ref box)) Join(sectionBox, section, box);
        }

        static void Join(Dictionary<int, Bounds> boxes, int key, Bounds box)
        {
            if (boxes.TryGetValue(key, out var have)) have.Encapsulate(box);
            else have = box;
            boxes[key] = have;
        }

        /// <summary>
        /// Colliders, mass and centre of mass of a body from what it carries. A section that rides whole is one box, an element
        /// that rides whole is one box, a loose piece its own box or hull.
        /// </summary>
        internal void Rebuild(BakedBody body)
        {
            using var perf = RupturePerf.Measure("Baked.Rebuild");
            float mass = Collide(body, out Vector3 centre);
            if (mass <= 0f) { Release(body); return; }
            body.rb.mass = weights[body.id] = Mathf.Max(1f, mass);
            // (Before it touches anything: the physics only tells of a lasting touch what could hear of it when the touch began.)
            if (mass > LiesHeavy && BakedBuilding.All.Count > 1 && !body.lean) { body.lean = body.gameObject.AddComponent<BakedLean>(); body.lean.body = body; }
            PutOnLayer(body, mass);
            body.rb.centerOfMass = centre;
            body.LiesAnew();
            body.radius = ReachOf(body, centre);
            body.rb.ResetInertiaTensor();
            body.rb.WakeUp();
        }

        // Gives a body its colliders. Returns its mass, kg, and its centre of mass in its own space.
        float Collide(BakedBody body, out Vector3 centre)
        {
            float mass = 0f; Vector3 moment = Vector3.zero;
            int boxesBefore = body.boxesUsed, hullsBefore = body.hullsUsed;
            body.boxesUsed = 0; body.hullsUsed = 0; body.carries = body.pieces.Count;
            // The whole elements it carries collide as one box per section they belong to (the box round those
            // of them that are here): a falling storey is a handful of boxes, not a thousand.
            // (One of only a few elements, as they lie at the end, collides as each of them: the box round a floor and the foot of its
            // walls held up what fell on it a metre above both.)
            bool apart = body.elements.Count <= building.boxesApart;
            bool coarse = body.pieces.Count > BakedBuilding.CoarseAbove;
            sectionBox.Clear(); hanging.Clear();
            // (In one of few elements only the loose pieces share boxes. Those stay broad: on narrow stumps a house that falls
            // against the next one stops and breaks up, instead of going over and taking it along.)
            outline.Look(body, all: apart);
            foreach (int m in body.elements)
            {
                var e = structure.elements[m];
                mass += e.mass; moment += e.bounds.center * e.mass;
                body.carries += structure.PieceCountOf(m);
                if (!apart) AddToSection(e.section, e.bounds);
                if (apart || outline.Sticks(e.bounds)) Box(body, e.bounds.center, e.bounds.size * Within);
            }

            // A part carrying many loose pieces (a falling tower with its wounds) does not get a collider for each:
            // they are taken into the boxes of their sections. A collider apiece made every rebuild of such a part
            // cost tens of milliseconds, and it is rebuilt at every blow it takes.
            foreach (int g in body.pieces)
            {
                mass += pieces.mass[g]; moment += pieces.centre[g] * pieces.mass[g];
                Collide(body, g, coarse);
            }

            foreach (var box in sectionBox.Values) Box(body, box.center, box.size * Within);
            foreach (var box in hanging.Values) Box(body, box.center, box.size * Within);
            // (Those it did not use before are off already.)
            for (int i = body.boxesUsed; i < boxesBefore; i++) body.boxes[i].enabled = false;
            for (int i = body.hullsUsed; i < hullsBefore; i++) body.hulls[i].gameObject.SetActive(false);
            centre = moment / mass;
            return mass;
        }

        // A loose piece's own collider, or with many of them its share of its section's.
        void Collide(BakedBody body, int g, bool coarse)
        {
            var e = structure.elements[pieces.elementOf[g]];
            ref readonly var piece = ref pieces.Baked(g);
            building.sawn.Has(g, out var bits);
            if (coarse)
            {
                var round = bits != null ? pieces.sawn[g] : Geometry.Across(piece.bounds, e.toStructure);
                AddToSection(e.section, round);
                if (outline.Sticks(round)) Join(hanging, pieces.elementOf[g], round);
            }
            else if (bits != null) foreach (var bit in bits) Hull(body, bit.Hull, Matrix4x4.identity);
            else if (piece.hull != HullKind.Box && building.common.HullOf(e.shape, pieces.InShape(g), pieces.IsSmaller(g)) is var hull && hull) Hull(body, hull, e.toStructure);
            else
            {
                var box = PieceColliders.BoxOf(piece, e.toStructure);
                Box(body, box.center, box.size);
            }
        }

        // Light rubble goes on the layer machines drive through, where the scene has one (RuptureManager).
        void PutOnLayer(BakedBody body, float mass)
        {
            int on = RuptureManager.Instance ? RuptureManager.LayerFor(mass, false) : 0;
            if (on == 0) on = building.layer;
            if (body.gameObject.layer != on) body.gameObject.layer = on;
            // Every hull it uses, each time: one made just now for a reused body starts on the building's layer.
            for (int i = 0; i < body.hullsUsed; i++) if (body.hulls[i].gameObject.layer != on) body.hulls[i].gameObject.layer = on;
        }

        // How far what a body carries reaches from its centre of mass, m.
        float ReachOf(BakedBody body, Vector3 centre)
        {
            float far = 0f;
            foreach (int m in body.elements) far = Mathf.Max(far, (structure.elements[m].bounds.center - centre).magnitude + structure.elements[m].bounds.extents.magnitude);
            foreach (int g in body.pieces) far = Mathf.Max(far, (pieces.centre[g] - centre).magnitude + 1.5f);
            return far;
        }

        /// <summary>The box round what a body collides with, in the world.</summary>
        internal static Bounds BoxRound(BakedBody body)
        {
            var round = new Bounds(body.Centre, Vector3.zero);
            for (int i = 0; i < body.boxesUsed; i++) round.Encapsulate(body.boxes[i].bounds);
            for (int i = 0; i < body.hullsUsed; i++) round.Encapsulate(body.hulls[i].bounds);
            return round;
        }

        static void Box(BakedBody body, Vector3 centre, Vector3 size)
        {
            BoxCollider box;
            if (body.boxesUsed < body.boxes.Count) box = body.boxes[body.boxesUsed];
            else { box = body.gameObject.AddComponent<BoxCollider>(); body.boxes.Add(box); }
            body.boxesUsed++;
            box.center = centre; box.size = size; box.enabled = true;
        }

        void Hull(BakedBody body, Mesh mesh, Matrix4x4 place)
        {
            if (body.hullsUsed == body.hulls.Count) body.hulls.Add(PieceColliders.NewHull(body.transform, building.layer));
            PieceColliders.Fit(body.hulls[body.hullsUsed++], mesh, place);
        }

        /// <summary>All the pieces a body carries, those of its whole elements first.</summary>
        internal void AddPieces(BakedBody body, List<int> to)
        {
            foreach (int m in body.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) to.Add(g);
            }

            to.AddRange(body.pieces);
        }

        /// <summary>A part that was frozen where it lay moves again, and so does what lies on it.</summary>
        internal void Unfreeze(BakedBody body)
        {
            if (!body.active || !body.frozen) return;
            if (body.IsLeaving) return;
            if (body.batch != null) { body.batch.Cancel(); body.batch = null; }   // it was about to be merged into the rubble: not now
            BodyBudget.GoesOn();
            body.frozen = false;
            body.rb.isKinematic = false;
            body.quietSince = body.slowSince = -1f;
            body.firm = false;
            body.born = building.Clock - building.freezeAfterLife;   // it may freeze again as soon as it has lain still
            body.left.Resume();
            body.rb.WakeUp();
            // What lay on it lies on something that moves now.
            LiesNoMore(body);
            BakedBuilding.WakeAbove(body.Centre, body.radius);
        }

        /// <summary>One that came back out of the merged rubble moves, or goes: so does what lay on it there.</summary>
        internal static void LiesNoMore(BakedBody body)
        {
            if (!body.asMerged) return;
            body.asMerged = false;
            RubbleMemory.LetGoOn(body.lay);
        }

        /// <summary>A part goes from the scene with all it carries. (replaced: something else shows it from now on. wake: what lay on it moves again.)</summary>
        internal void Vanish(BakedBody body, bool replaced = false, bool wake = true)
        {
            Vector3 was = body.Centre; float size = body.radius;
            if (replaced) body.asMerged = false;
            if (building.tapes == 0) merged.Clear();
            else if (replaced) merged.Add((body, body.use));
            foreach (int g in body.pieces) pieces.Put(g, Gone);
            foreach (int m in body.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) pieces.Put(g, Gone);
                pieces.PutElement(m, ElementBroken);
            }
            Release(body);
            LiesNoMore(body);
            if (!replaced && wake) BakedBuilding.WakeAbove(was, size);
        }

        /// <summary>For a moment a freed part does not collide with what struck it out.</summary>
        internal void Spare(BakedBody body, Rigidbody striker)
        {
            striker.GetComponentsInChildren(strikerColliders);
            foreach (var sc in strikerColliders) if (Colliders.IsSolid(sc)) Spare(body, sc, 0.6f);
        }

        /// <summary>For so many seconds a freed part does not collide with something.</summary>
        internal void Spare(BakedBody body, Collider with, float seconds)
        {
            float until = building.Clock + seconds;
            for (int i = 0; i < body.boxesUsed; i++) { Physics.IgnoreCollision(body.boxes[i], with, true); spared.Add((body.boxes[i], with, until)); }
            for (int i = 0; i < body.hullsUsed; i++) { Physics.IgnoreCollision(body.hulls[i], with, true); spared.Add((body.hulls[i], with, until)); }
        }

        /// <summary>For some of them that moment is over.</summary>
        internal void EndSparing()
        {
            float now = building.Clock;
            for (int i = spared.Count - 1; i >= 0; i--)
                if (spared[i].until <= now && spared[i].piece && spared[i].striker) Physics.IgnoreCollision(spared[i].piece, spared[i].striker, false);
            // (In one go: a ball through a storey spares hundreds at once, and each that is taken out by itself moves all the later ones up.)
            int kept = 0;
            for (int i = 0; i < spared.Count; i++) if (spared[i].until > now) spared[kept++] = spared[i];
            spared.RemoveRange(kept, spared.Count - kept);
        }
    }
}
