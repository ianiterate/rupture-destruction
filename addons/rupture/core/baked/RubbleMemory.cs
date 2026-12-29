// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What the merged rubble of a baked building was made of, so that it can break again (see <see cref="BakedBuilding.rubbleBreaks"/>).
    /// Where something strikes it, a heap of a few metres becomes the loose parts it was, each where it lay. They lie still until they are
    /// struck themselves, or until what they lie on moves; those that nothing disturbs are merged again after a while.
    /// </summary>
    sealed class RubbleMemory
    {
        const float Touches = 0.05f;    // m, between the boxes round two parts of which one lies on the other
        const float Higher = 0.02f;     // m, that it reaches above it at least

        /// <summary>A part as it lay when it was merged.</summary>
        sealed class Part
        {
            public int[] elements, pieces;
            public Vector3 position;
            public Quaternion rotation;
            public Bounds box;          // round it, in the world
            public BakedBody body;      // which it was, and which use of that: for a recording
            public int use;
        }

        /// <summary>Parts that lay near each other: they come back together.</summary>
        internal sealed class Heap
        {
            internal readonly RubbleField.Group group = new();
            internal Bounds box;
            readonly List<Part> parts = new();

            /// <summary>One more part lies in it, so far (m) lower than its body does.</summary>
            internal void Add(BakedBody body, float down)
            {
                var round = BuildingBodies.BoxRound(body);
                round.center += Vector3.down * down;
                if (parts.Count == 0) box = round;
                else box.Encapsulate(round);
                body.transform.GetPositionAndRotation(out var position, out var rotation);
                parts.Add(new Part { elements = AllOf(body.elements), pieces = AllOf(body.pieces), position = position + Vector3.down * down, rotation = rotation, box = round, body = body, use = body.use });
            }

            static int[] AllOf(HashSet<int> set)
            {
                var all = new int[set.Count];
                set.CopyTo(all);
                return all;
            }

            /// <summary>Its parts.</summary>
            internal int Count => parts.Count;

            internal IEnumerable<(int[] elements, int[] pieces)> Contents { get { foreach (var part in parts) yield return (part.elements, part.pieces); } }

            /// <summary>The boxes round its parts (for the tests).</summary>
            internal IEnumerable<Bounds> Boxes { get { foreach (var part in parts) yield return part.box; } }

            /// <summary>Whether a ball comes within the box round one of its parts.</summary>
            internal bool IsReached(Vector3 point, float radius)
            {
                float r2 = radius * radius;
                if (box.SqrDistance(point) > r2) return false;
                foreach (var part in parts) if (part.box.SqrDistance(point) <= r2) return true;
                return false;
            }

            /// <summary>Whether a beam passes through the box round one of its parts.</summary>
            internal bool IsReached(in Fan fan)
            {
                if (!fan.Touches(box)) return false;
                foreach (var part in parts) if (fan.Touches(part.box)) return true;
                return false;
            }

            /// <summary>Whether one of its parts lies on something with that box round it.</summary>
            internal bool Rests(Bounds under)
            {
                if (!Near(box, under)) return false;
                foreach (var part in parts) if (RubbleMemory.LiesOn(part.box, under)) return true;
                return false;
            }

            /// <summary>Every part is a body again, as it lay.</summary>
            internal void ComeBack(RubbleMemory to)
            {
                foreach (var part in parts) to.Return(part);
            }
        }

        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PieceReach reached;

        readonly List<Heap> heaps = new();
        readonly List<Heap> found = new();
        readonly List<BakedBody> lying = new();     // those that came back and have not moved since (and some that have: see LetGo)

        // What has begun to move, of any building: what lay on that is looked for next. One after another, never one inside the other.
        static readonly List<Bounds> moving = new();
        static bool letsGo;

        /// <summary>Initializes a new instance of the <see cref="RubbleMemory"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal RubbleMemory(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            reached = building.reached;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            moving.Clear();
            letsGo = false;
        }

        /// <summary>How many parts lie in the merged rubble and can come back.</summary>
        internal int Count
        {
            get
            {
                int count = 0;
                foreach (var heap in heaps) count += heap.Count;
                return count;
            }
        }

        /// <summary>The heaps that lie there now, in the order they came (for the tests).</summary>
        internal IReadOnlyList<Heap> Heaps => heaps;

        /// <summary>The heaps are in the rubble field from now on.</summary>
        internal void Keep(List<Heap> merged)
        {
            foreach (var heap in merged)
            {
                heap.group.struck = building;
                heap.group.dropped = () => Lose(heap);
                heaps.Add(heap);
                Mark(heap, true);
            }
        }

        // Each of its pieces can come back, or no longer.
        void Mark(Heap heap, bool lies)
        {
            pieces.inRubble ??= new bool[pieces.state.Length];
            foreach (var (elements, single) in heap.Contents)
            {
                foreach (int m in elements)
                {
                    var (first, end) = structure.PiecesOf(m);
                    for (int g = first; g < end; g++) pieces.inRubble[g] = lies;
                }

                foreach (int g in single) pieces.inRubble[g] = lies;
            }
        }

        // The rubble field has dropped it: it is gone for good, and what was kept for it (its marks, its cracks) with it.
        void Lose(Heap heap)
        {
            if (!heaps.Remove(heap)) return;
            Mark(heap, false);
            foreach (var (elements, single) in heap.Contents)
            {
                foreach (int m in elements) pieces.PutElement(m, ElementBroken);
                foreach (int g in single) pieces.Put(g, Gone);
            }
        }

        /// <summary>The rubble stays where it is, but nothing is known of it any more: the building is put back whole, or goes.</summary>
        internal void Forget()
        {
            foreach (var heap in heaps)
            {
                heap.group.struck = null;
                heap.group.dropped = null;
            }

            heaps.Clear();
            lying.Clear();
            pieces.inRubble = null;
        }

        // (While a recording is shown nothing moves.)
        bool MayWake => heaps.Count > 0 && building.replay == null;

        /// <summary>A blow lands: the heaps within its reach are loose parts again, for it to break.</summary>
        internal void Wake(Vector3 point, float radius)
        {
            if (!MayWake) return;
            found.Clear();
            foreach (var heap in heaps) if (heap.IsReached(point, radius)) found.Add(heap);
            ReturnFound();
        }

        /// <summary>The same for a blow that breaks only what it can pay for: with less energy, J, than the cheapest piece there takes it leaves the rubble as it is.</summary>
        internal void Wake(Vector3 point, float radius, float energy)
        {
            if (MayWake && CheapestWithin(point, radius) <= energy) Wake(point, radius);
        }

        /// <summary>A beam sweeps over it.</summary>
        internal void Wake(in Fan fan)
        {
            if (!MayWake) return;
            found.Clear();
            foreach (var heap in heaps) if (heap.IsReached(fan)) found.Add(heap);
            ReturnFound();
        }

        float CheapestWithin(Vector3 point, float radius)
        {
            float least = float.PositiveInfinity;
            foreach (var heap in heaps)
            {
                if (!heap.IsReached(point, radius)) continue;
                foreach (var (elements, single) in heap.Contents)
                {
                    foreach (int m in elements)
                    {
                        var (first, end) = structure.PiecesOf(m);
                        for (int g = first; g < end; g++) least = Mathf.Min(least, reached.PriceOf(pieces.mass[g], g));
                    }

                    foreach (int g in single) least = Mathf.Min(least, reached.PriceOf(pieces.mass[g], g));
                }
            }

            return least;
        }

        void ReturnFound()
        {
            if (found.Count == 0) return;
            using var perf = RupturePerf.Measure("Baked.WakeRubble");
            foreach (var heap in found)
            {
                heaps.Remove(heap);
                RubbleField.Release(heap.group);
                Mark(heap, false);
                heap.ComeBack(this);
            }

            found.Clear();
        }

        void Return(Part part)
        {
            var body = bodies.PutBack(part.position, part.rotation);
            bodies.merged.Remove((part.body, part.use));
            foreach (var tape in building.taping) tape.Returns(part.body, part.use, part.elements, part.pieces, Time.time, body.Pose);
            foreach (int m in part.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) pieces.Put(g, body.id);
                pieces.PutElement(m, body.id);
                body.elements.Add(m);
            }

            foreach (int g in part.pieces)
            {
                pieces.Put(g, body.id);
                body.pieces.Add(g);
            }

            bodies.Rebuild(body);
            BuildingBodies.Freeze(body, building.Clock);
            body.asMerged = true;
            lying.Add(body);
            body.born = building.Clock - Mathf.Max(1f, building.freezeAfterLife);     // (it has lain there for long: what strikes it now breaks it)
            body.lay = part.box;
        }

        /// <summary>
        /// Something that came back out of the rubble moves, or is gone: what lay on it, loose or merged, of any building, moves too, and
        /// what lay on that. (What lies beside it or under it stays.)
        /// </summary>
        /// <param name="box">The box that was round it, in the world.</param>
        internal static void LetGoOn(Bounds box)
        {
            moving.Add(box);
            if (letsGo) return;
            letsGo = true;
            try
            {
                for (int i = 0; i < moving.Count; i++)
                    foreach (var building in BakedBuilding.All) building.memory?.LetGo(moving[i]);
                RuptureDebris.LetGo(moving);
            }
            finally
            {
                moving.Clear();
                letsGo = false;
            }
        }

        void LetGo(Bounds under)
        {
            if (building.replay != null) return;
            found.Clear();
            foreach (var heap in heaps) if (heap.Rests(under)) found.Add(heap);
            ReturnFound();
            int still = 0;
            for (int i = 0; i < lying.Count; i++)
            {
                var body = lying[i];
                if (!body.active || !body.asMerged) continue;
                if (body.frozen && !body.IsLeaving && LiesOn(body.lay, under)) { bodies.Unfreeze(body); continue; }
                lying[still++] = body;
            }

            lying.RemoveRange(still, lying.Count - still);
        }

        static bool LiesOn(Bounds box, Bounds under) => box.max.y > under.max.y + Higher && box.center.y > under.center.y && Near(box, under);

        static bool Near(Bounds one, Bounds other)
        {
            Vector3 apart = one.center - other.center, reach = one.extents + other.extents;
            return Mathf.Abs(apart.x) <= reach.x + Touches && Mathf.Abs(apart.y) <= reach.y + Touches && Mathf.Abs(apart.z) <= reach.z + Touches;
        }
    }
}
