// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>Loose parts of a baked building that lie still: they are frozen where they lie, merged into the rubble field, or taken away.</summary>
    sealed class BuildingRubble
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly BuildingBends bendLook;
        readonly BuildingCracks crackLook;
        readonly BuildingMarks marks;
        readonly PartRests rests;
        readonly PartWeights weights;
        readonly ProppedParts proppedParts;
        readonly PartLandings landings;
        readonly LeavingParts leaving;
        readonly RubbleMemory memory;

        float nextMerge;
        const float HeapSide = 4f;          // m: rubble that can break again comes back that much of it at a time
        readonly List<(BakedBody body, float down, Vector3Int heap)> gathered = new();
        readonly Dictionary<long, int> mergeCount = new();
        const float AskAgain = 2f;          // s
        const float WaitsForMore = 3f;      // s, that a few parts wait for others to be merged with
        const float SoonAfter = 0.3f, SoonWaits = 0.5f;     // s, and a batch of so few: when frames are too long because of what lies there (see RuptureManager.MergesSooner)
        const int SoonBatch = 4;
        const int MostInBatch = 160;         // bodies merged in one go
        static readonly Plane[] viewPlanes = new Plane[6];
        const float ComesDownAfter = 5f;    // s, that a part has been held in mid-fall: until then it goes on when the camera comes near

        /// <summary>Initializes a new instance of the <see cref="BuildingRubble"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingRubble(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            debris = building.debris;
            bendLook = building.bendLook;
            crackLook = building.crackLook;
            marks = building.marks;
            rests = building.rests;
            weights = building.weights;
            proppedParts = building.proppedParts;
            landings = building.landings;
            leaving = building.leaving;
            memory = building.memory;
        }

        float MergeAfter => RuptureManager.MergesSooner ? Mathf.Min(SoonAfter, building.mergeSettledAfter) : building.mergeSettledAfter;
        float LateAfter => MergeAfter + (RuptureManager.MergesSooner ? SoonWaits : WaitsForMore);
        int FullBatch => RuptureManager.MergesSooner ? Mathf.Min(SoonBatch, building.mergeBatch) : building.mergeBatch;

        /// <summary>The next batch need not wait.</summary>
        internal void Forget() => nextMerge = 0f;

        /// <summary>
        /// Rubble that has lain frozen for a while is handed to the scene's rubble field, a ground cell at a time: it becomes part
        /// of that cell's one mesh and collider, and its bodies go back to the pool.
        /// </summary>
        internal void MergeSettled()
        {
            float now = building.Clock;
            if (building.mergeSettledAfter <= 0f || now < nextMerge) return;
            nextMerge = now + 0.2f;
            var field = RubbleField.Instance;
            if (!field || RubbleField.InFlight >= 2) return;
            using var perf = RupturePerf.Measure("Baked.Merge");
            if (!FindFullCell(field, now, out long cell)) return;
            var batch = HandCell(field, cell, now, out var group);
            if (batch == null) return;
            var heaps = building.rubbleBreaks ? HandHeaps(batch, group) : null;
            field.Commit(batch, () =>
            {
                if (heaps != null && building.IsReady) memory.Keep(heaps);
                foreach (var body in group) if (body.active && body.frozen && body.batch == batch) bodies.Vanish(body, replaced: true);
            });
        }

        // What lies in a ground cell for good, handed to a new batch. Null when nothing does. (What can break again is handed over after that, see HandHeaps.)
        RubbleField.Batch HandCell(RubbleField field, long cell, float now, out List<BakedBody> group)
        {
            RubbleField.Batch batch = null;
            group = null;
            gathered.Clear();
            foreach (var body in bodies.all)
            {
                if (!Mergeable(body, now) || field.CellOf(body.Centre) != cell || !LiesForGood(body, now, out float down)) continue;
                if (batch == null)
                {
                    batch = field.Begin(body.Centre);
                    batch.onTape = building.tapes > 0;
                    group = new List<BakedBody>();
                }

                if (building.rubbleBreaks) gathered.Add((body, down, HeapOf(body)));
                else Hand(body, batch, down);
                body.batch = batch;
                group.Add(body);
                if (group.Count == MostInBatch) break;
            }

            return batch;
        }

        static Vector3Int HeapOf(BakedBody body) => Vector3Int.FloorToInt(body.Centre / HeapSide);

        // The parts gathered, handed over a heap at a time: each can be taken out of the rubble again by itself.
        List<RubbleMemory.Heap> HandHeaps(RubbleField.Batch batch, List<BakedBody> group)
        {
            gathered.Sort((a, b) =>
            {
                int by = a.heap.x.CompareTo(b.heap.x);
                if (by == 0) by = a.heap.z.CompareTo(b.heap.z);
                if (by == 0) by = a.heap.y.CompareTo(b.heap.y);
                return by != 0 ? by : a.body.id.CompareTo(b.body.id);
            });
            group.Clear();
            var heaps = new List<RubbleMemory.Heap>();
            for (int i = 0; i < gathered.Count; i++)
            {
                var (body, down, at) = gathered[i];
                if (i == 0 || at != gathered[i - 1].heap)
                {
                    heaps.Add(new RubbleMemory.Heap());
                    batch.Begin(heaps[^1].group);
                }

                Hand(body, batch, down);
                heaps[^1].Add(body, down);
                group.Add(body);
            }

            gathered.Clear();
            return heaps;
        }

        // The ground cell with the most settled parts, once there are enough, or the first one where some have waited too long.
        bool FindFullCell(RubbleField field, float now, out long cell)
        {
            mergeCount.Clear();
            cell = 0;
            int most = 0;
            bool waited = false;
            float lateAfter = LateAfter;
            foreach (var body in bodies.all)
            {
                if (!Mergeable(body, now)) continue;
                long key = field.CellOf(body.Centre);
                mergeCount.TryGetValue(key, out int n);
                mergeCount[key] = ++n;
                bool late = now - body.frozenAt > lateAfter;
                if (n > most || (late && !waited)) { most = n; cell = key; }
                waited |= late;
            }

            return most > 0 && (most >= FullBatch || waited);
        }

        // Merged rubble stays where it is for good, so only what lies on something that stays is merged. What lies on another loose
        // part or on the building waits (and merges once that has); what has nothing under it any more is not settled at all, and
        // falls. One held in mid-fall behind the camera is put down first, `down` metres.
        bool LiesForGood(BakedBody body, float now, out float down)
        {
            down = 0f;
            int on;
            if (body.left.held) on = PartRests.FindFloor(body, out down) ? 1 : 0;
            else on = PartRests.RestsOn(body);
            if (on > 0) return true;
            // (Let go once and settled in the same place again: it lies on its edges, with nothing under its middle.)
            if (on < 0 && (body.letDownAt - body.Centre).sqrMagnitude > 0.01f)
            {
                body.letDownAt = body.Centre;
                bodies.Unfreeze(body);
            }
            else body.mergeAgain = now + AskAgain;   // (until then it does not keep the rubble of other cells waiting)
            return false;
        }

        bool Mergeable(BakedBody body, float now)
        {
            if (!body.active || !body.frozen || now < body.mergeAgain || body.IsLeaving || IsMerging(body) || body.left.Hangs || leaving.IsTimed(body)) return false;
            float lies = body.left.held ? Mathf.Max(MergeAfter, ComesDownAfter) : MergeAfter;
            // Heavier parts stay bodies: something that hits them hard enough can still shove them. And so does what a field may yet move.
            return now - body.frozenAt >= lies && body.rb.mass < building.mergeBelowMass && !RuptureField.MayWake(body.Centre);
        }

        internal static bool IsMerging(BakedBody body) => body.batch != null && !body.batch.Cancelled;

        // Everything a body is drawn from and collides with, as it lies, into a batch for the rubble field.
        void Hand(BakedBody body, RubbleField.Batch batch, float down)
        {
            var s = structure;
            var lower = Matrix4x4.Translate(Vector3.down * down);
            Matrix4x4 frame = lower * body.transform.localToWorldMatrix;
            foreach (int m in body.elements)
            {
                var mod = s.elements[m];
                var shape = s.shapes[mod.shape];
                var matrix = frame * mod.toStructure;
                for (int sub = 0; sub < shape.wholeMaterials.Length; sub++) batch.Add(bendLook.WholeMesh(m), sub, s.materials[shape.wholeMaterials[sub]], matrix);
                HandDecoration(mod.decoration, batch, matrix);
            }
            foreach (int g in body.pieces)
            {
                if (building.sawn.Has(g))
                {
                    var (made, materials) = building.sawnLook.MeshOf(g);
                    for (int sub = 0; sub < materials.Length; sub++) batch.Add(made, sub, s.materials[materials[sub]], frame);
                    continue;
                }

                var mod = s.elements[pieces.elementOf[g]];
                var shape = s.shapes[mod.shape];
                bool smaller = pieces.IsSmaller(g);
                var mesh = smaller ? shape.smallerMesh : bendLook.PieceMesh(pieces.elementOf[g]);
                ref readonly var p = ref pieces.Baked(g);
                var matrix = frame * mod.toStructure;
                if (p.subMeshSurface >= 0) batch.Add(mesh, p.subMeshSurface, s.materials[shape.surface], matrix);
                if (p.subMeshInside >= 0) batch.Add(mesh, p.subMeshInside, s.materials[shape.inside], matrix);
                if (!smaller) HandDecoration(mod.decoration, g - mod.firstPiece, batch, matrix);
            }

            crackLook.Hand(body, batch, frame);
            marks.Hand(body, batch, frame);
            // Merged rubble cannot be pushed any more, so a vehicle must not be able to get stuck on it: where the
            // scene has a layer vehicles ignore (RuptureManager), its collision goes there. Falling rubble still lands on it.
            var manager = RuptureManager.Instance;
            int onLayer = manager && manager.vehicleIgnoresBelow > 0f && RuptureManager.DebrisLayer > 0 ? RuptureManager.DebrisLayer : body.gameObject.layer;
            var t = body.transform;
            for (int i = 0; i < body.boxesUsed; i++) batch.AddBox(t.TransformPoint(body.boxes[i].center) + Vector3.down * down, t.rotation, body.boxes[i].size, onLayer);
            for (int i = 0; i < body.hullsUsed; i++) batch.AddHull(body.hulls[i].sharedMesh, lower * body.hulls[i].transform.localToWorldMatrix, onLayer);
        }

        /// <summary>
        /// Past the cap on settled rubble, the oldest goes: at once where nobody sees it, sinking into the ground where they do. In
        /// a level with a Rupture World the oldest goes, wherever the player looks: which one goes may not differ between rounds.
        /// </summary>
        internal void RetireSettled()
        {
            if (BakedBuilding.FrozenBodies <= BakedBuilding.MaxSettled) return;
            bool sees = !RuptureWorld.Repeats && TakeView();
            BakedBody oldestSeen = null, oldestUnseen = null;
            foreach (var body in bodies.all)
            {
                if (!body.active || !body.frozen || body.IsLeaving || !MayRetire(body)) continue;
                if (MayBeSeen(body, sees)) oldestSeen = Older(oldestSeen, body);
                else oldestUnseen = Older(oldestUnseen, body);
            }

            // (One that was let go of a moment ago, by something under it that went, is not lying any more: it would fall through the ground.)
            if (StillLies(oldestUnseen)) bodies.Vanish(oldestUnseen);
            else if (StillLies(oldestSeen)) leaving.Begin(oldestSeen, PieceEnd.Sink, BakedBuilding.SinkTime);
        }

        static bool StillLies(BakedBody body) => body != null && body.frozen;

        // (What still has a whole part in it is left, and what is on its way into the rubble field.)
        static bool MayRetire(BakedBody body) => body.elements.Count == 0 && !IsMerging(body) && !body.left.Hangs;

        // What the main camera sees now, for InView. False: there is none. (Looking it up is a scene search: only when something has to go.)
        static bool TakeView()
        {
            var camera = Camera.main;
            if (camera) GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
            return camera;
        }

        // (Where every round has to be the same, all of it counts as seen.)
        static bool MayBeSeen(BakedBody body, bool sees) => RuptureWorld.Repeats || (sees && InView(body));

        static bool InView(BakedBody body) => GeometryUtility.TestPlanesAABB(viewPlanes, new Bounds(body.rb.worldCenterOfMass, Vector3.one * (body.radius * 2f)));

        static BakedBody Older(BakedBody one, BakedBody other) => one == null || other.frozenAt < one.frozenAt ? other : one;

        /// <summary>Rubble that has come to rest stops being simulated: it stays where it lies, solid, until something disturbs it.</summary>
        internal void FreezeSettled()
        {
            using var perf = RupturePerf.Measure("Baked.Freeze");
            float now = building.Clock;
            weights.NextStep();
            foreach (var body in bodies.all)
            {
                if (!body.active || body.frozen || body.IsLeaving) continue;
                body.peakFall = Mathf.Max(body.peakFall * 0.97f, -body.rb.linearVelocity.y);
                HoldBack(body.rb);
                landings.StepFoot(body);
                landings.FeelLanding(body, now);
                body.lastSpin = body.rb.angularVelocity;
                body.lastVelocity = body.rb.linearVelocity;
                // What lies on too little does not wait until it lies still: on a few stumps a house rocks for seconds.
                if (weights.LiesOnTooLittle(body, now))
                {
                    weights.sinking.Add(body);
                    if (now >= body.nextLetDown && proppedParts.StandsInStoreys(body)) proppedParts.all.Add(body);
                    body.quietSince = -1f;
                }
                // What has come to rest but is only propped there does not stay: it comes down.
                else if (proppedParts.CannotStay(body, now)) { proppedParts.all.Add(body); body.quietSince = -1f; }
                else if (HasSettled(body, now)) BuildingBodies.Freeze(body, now);
            }

            foreach (var body in proppedParts.all) { rests.FindRests(body); proppedParts.LetDown(body); }
            proppedParts.all.Clear();
            foreach (var body in weights.sinking) weights.SinkOn(body);
            weights.sinking.Clear();
        }

        // Rubble squeezed under a landing part can be shot out far faster than anything in a collapse
        // really moves. Nothing leaves sideways or upward faster than a blast would throw it.
        static void HoldBack(Rigidbody rb)
        {
            Vector3 v = rb.linearVelocity;
            float sideways = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            if (rb.mass >= BakedBuilding.MaxThrowMass || (sideways <= BakedBuilding.MaxThrow && v.y <= BakedBuilding.MaxThrow * 0.6f)) return;
            float k = sideways > BakedBuilding.MaxThrow ? BakedBuilding.MaxThrow / sideways : 1f;
            rb.linearVelocity = new Vector3(v.x * k, Mathf.Min(v.y, BakedBuilding.MaxThrow * 0.6f), v.z * k);
            BakedBuilding.Tamed++;
        }

        // Whether it has lain still for long enough, and nothing is likely to move it.
        bool HasSettled(BakedBody body, float now)
        {
            bool still = body.rb.linearVelocity.sqrMagnitude < building.stillSpeed * building.stillSpeed && body.rb.angularVelocity.sqrMagnitude < building.stillSpeed * building.stillSpeed;
            if (!still) { body.quietSince = -1f; return false; }
            if (body.quietSince < 0f) body.quietSince = now;
            if (now - body.born < building.freezeAfterLife || now - body.quietSince < building.freezeAfterStill) return false;
            if (body.pushers > 0) return false;   // a vehicle is resting on it or against it: it stays loose
            bool toLookAt = !body.firm && body.radius > 2f && body.elements.Count + body.pieces.Count > 1 && proppedParts.StandsTall(body);   // (see CannotStay)
            return !toLookAt;
        }

        /// <summary>Stops a part where it is. True: in mid-fall. One that lay still is settled rubble from now on, like any other.</summary>
        internal bool Hold(BakedBody body)
        {
            bool falling = !body.Lies;
            return BuildingBodies.Freeze(body, building.Clock) && falling;
        }

        /// <summary>A part goes at once, also when it was on its way into the rubble field.</summary>
        internal void TakeAway(BakedBody body)
        {
            body.batch?.Cancel();
            body.batch = null;
            // (Nothing that stays lies on it, so nothing has to be woken.)
            bodies.Vanish(body, wake: false);
        }

        void HandDecoration(int number, RubbleField.Batch batch, Matrix4x4 matrix)
        {
            var decoration = debris.DecorationOf(number);
            if (decoration == null) return;
            for (int sub = 0; sub < decoration.materials.Length; sub++) batch.Add(decoration.mesh, sub, structure.materials[decoration.materials[sub]], matrix);
        }

        void HandDecoration(int number, int piece, RubbleField.Batch batch, Matrix4x4 matrix)
        {
            var decoration = debris.DecorationOf(number);
            if (decoration == null) return;
            for (int i = decoration.firstPart[piece]; i < decoration.firstPart[piece + 1]; i++)
                batch.Add(decoration.mesh, decoration.materials.Length + i, structure.materials[decoration.partMaterials[i]], matrix);
        }
    }
}
