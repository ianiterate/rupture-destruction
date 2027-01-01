// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Which bricks stand. Mortar keeps bricks apart and hardly holds them together: a brick stands because it rests on what is
    /// under it, or leans out a little from one beside it that stands. Touching one that stands is not enough, so none hangs from
    /// those above it. What is not brick (a concrete column, a steel beam) holds on to all it touches.
    /// <para>What was built further out than bricks can lean (an arch, the bricks over a window, a ledge) stays as it was built,
    /// until what it leans on is gone. Of an arch that is both its sides.</para>
    /// </summary>
    sealed class MasonrySupport
    {
        const float Same = 0.02f;           // m: a difference in lean smaller than this is none
        const float Opposite = -0.5f;       // the cosine between two sides that face each other
        const float Nowhere = float.PositiveInfinity;

        enum Side : byte { Below, Beside, Above }

        readonly Bounds[] box;
        readonly bool[] grounded, brick;
        readonly float reach;

        // The neighbours of piece i are those from start[i] up to start[i + 1], and where each lies, seen from it.
        readonly int[] start, other;
        readonly Side[] side;

        // How far each leans out, m: as it was built, and now. And how far it may, which only ever becomes less.
        readonly float[] built, allowed;
        float[] lean;
        bool[] stands;
        // Whether it leans on both sides of an arch, so that it needs also the one further out.
        readonly bool[] bridges;

        // Whom to look at again.
        readonly Queue<int> queue = new();
        readonly bool[] queued;

        /// <summary>Initializes a new instance of the <see cref="MasonrySupport"/> class, of pieces that all stand as they were built.</summary>
        /// <param name="box">The box round each, in a space where y is up.</param>
        /// <param name="neighbours">Those that each touches.</param>
        /// <param name="grounded">Whether it stands on the ground or in a foundation.</param>
        /// <param name="brick">Whether it is brick.</param>
        /// <param name="reach">How far bricks may lean out over nothing, m.</param>
        internal MasonrySupport(Bounds[] box, IReadOnlyList<List<int>> neighbours, bool[] grounded, bool[] brick, float reach)
            : this(box, StartsOf(neighbours), InARow(neighbours), grounded, brick, reach)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MasonrySupport"/> class, of pieces that all stand as they were built.</summary>
        /// <param name="box">The box round each, in a space where y is up.</param>
        /// <param name="start">The neighbours of piece i are those from start[i] up to start[i + 1].</param>
        /// <param name="other">The neighbours of all, one after the other.</param>
        /// <param name="grounded">Whether it stands on the ground or in a foundation.</param>
        /// <param name="brick">Whether it is brick.</param>
        /// <param name="reach">How far bricks may lean out over nothing, m.</param>
        internal MasonrySupport(Bounds[] box, int[] start, int[] other, bool[] grounded, bool[] brick, float reach)
        {
            this.box = box;
            this.grounded = grounded;
            this.brick = brick;
            this.reach = Mathf.Max(0f, reach);
            this.start = start;
            this.other = other;
            int n = box.Length;
            side = new Side[start[n]];
            for (int i = 0; i < n; i++)
                for (int k = start[i]; k < start[i + 1]; k++) side[k] = SideOf(box[i], box[other[k]]);
            built = new float[n];
            allowed = new float[n];
            queued = new bool[n];
            bridges = new bool[n];
            AsBuilt();
        }

        static int[] StartsOf(IReadOnlyList<List<int>> neighbours)
        {
            var starts = new int[neighbours.Count + 1];
            for (int i = 0; i < neighbours.Count; i++) starts[i + 1] = starts[i] + neighbours[i].Count;
            return starts;
        }

        static int[] InARow(IReadOnlyList<List<int>> neighbours)
        {
            var all = new List<int>();
            foreach (var list in neighbours) all.AddRange(list);
            return all.ToArray();
        }

        // Where another lies: on the side on which the two have least in common.
        static Side SideOf(Bounds own, Bounds its)
        {
            Vector3 away = its.center - own.center, both = own.extents + its.extents;
            float up = away.y / Mathf.Max(1e-5f, both.y), along = Mathf.Max(Mathf.Abs(away.x) / Mathf.Max(1e-5f, both.x), Mathf.Abs(away.z) / Mathf.Max(1e-5f, both.z));
            if (Mathf.Abs(up) < along) return Side.Beside;
            return up < 0f ? Side.Below : Side.Above;
        }

        // How far each leans out while all of them are there, and so how far it may from now on.
        void AsBuilt()
        {
            int n = box.Length;
            var all = new bool[n];
            for (int i = 0; i < n; i++)
            {
                all[i] = true;
                allowed[i] = Nowhere;
            }

            lean = built;
            Measure(all);
            lean = new float[n];
            stands = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (brick[i]) allowed[i] = Mathf.Max(reach, built[i] + Same);
            }

            FindBridges();
        }

        // From where the two sides of an arch meet, down to its feet.
        void FindBridges()
        {
            queue.Clear();
            for (int i = 0; i < box.Length; i++)
            {
                if (!Spans(i) || !MeetsHere(i)) continue;
                bridges[i] = true;
                queue.Enqueue(i);
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                for (int k = start[i]; k < start[i + 1]; k++)
                {
                    int j = other[k];
                    if (side[k] == Side.Above || bridges[j] || !Spans(j) || built[j] > built[i]) continue;
                    bridges[j] = true;
                    queue.Enqueue(j);
                }
            }
        }

        // Whether it stands only because it was built so: it leans out further than bricks do.
        bool Spans(int i) => brick[i] && built[i] > reach && !float.IsInfinity(built[i]);

        // Whether it leans on two that lie on opposite sides of it, and on one of them clearly.
        bool MeetsHere(int i)
        {
            for (int k = start[i]; k < start[i + 1]; k++)
            {
                if (side[k] == Side.Above || built[other[k]] >= built[i]) continue;
                var one = Level(i, other[k]);
                for (int l = start[i]; l < start[i + 1]; l++)
                    if (side[l] != Side.Above && built[other[l]] <= built[i] + Same && Vector2.Dot(one, Level(i, other[l])) < Opposite) return true;
            }

            return false;
        }

        // The way from one to another, seen from above.
        Vector2 Level(int from, int to)
        {
            Vector3 way = box[to].center - box[from].center;
            return new Vector2(way.x, way.z).normalized;
        }

        /// <summary>Which of the pieces that are there stand.</summary>
        /// <param name="there">Whether each is still there.</param>
        /// <returns>One for each piece. It is this object's own, and changes at the next call.</returns>
        internal bool[] Standing(bool[] there)
        {
            do Measure(there);
            while (LostTheirArch(there));
            for (int i = 0; i < stands.Length; i++) stands[i] = there[i] && Stands(i);
            HangAsBuilt(there);
            return stands;
        }

        // A piece that hung from others even as it was built (a chip on the underside of a wall over a door) goes on doing so, and holds up nothing.
        void HangAsBuilt(bool[] there)
        {
            queue.Clear();
            for (int i = 0; i < stands.Length; i++) if (stands[i]) queue.Enqueue(i);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                for (int k = start[i]; k < start[i + 1]; k++)
                {
                    int j = other[k];
                    if (stands[j] || !there[j] || !float.IsInfinity(built[j])) continue;
                    stands[j] = true;
                    queue.Enqueue(j);
                }
            }
        }

        bool Stands(int i) => lean[i] <= allowed[i] && !float.IsInfinity(lean[i]);

        // Those of an arch that lost one further out lean as other bricks do from here on. Whether there were any.
        bool LostTheirArch(bool[] there)
        {
            bool any = false;
            for (int i = 0; i < box.Length; i++)
            {
                if (!there[i] || !bridges[i] || allowed[i] <= reach || HasAllFurtherOut(i, there)) continue;
                allowed[i] = reach;
                any = true;
            }

            return any;
        }

        bool HasAllFurtherOut(int i, bool[] there)
        {
            for (int k = start[i]; k < start[i + 1]; k++)
            {
                int j = other[k];
                if (side[k] != Side.Above && bridges[j] && built[j] >= built[i] - Same && !(there[j] && Stands(j))) return false;
            }

            return true;
        }

        // How far each of those that are there leans out, from the ground up: again and again, until nothing changes.
        void Measure(bool[] there)
        {
            queue.Clear();
            for (int i = 0; i < box.Length; i++)
            {
                lean[i] = there[i] && grounded[i] ? 0f : Nowhere;
                queued[i] = false;
                if (lean[i] <= 0f) queue.Enqueue(i);
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                queued[i] = false;
                if (!Stands(i)) continue;
                for (int k = start[i]; k < start[i + 1]; k++)
                {
                    int j = other[k];
                    if (!there[j] || lean[j] <= 0f) continue;
                    float now = brick[j] ? LeanOf(j) : 0f;
                    if (now >= lean[j] - 1e-4f) continue;
                    lean[j] = now;
                    if (queued[j]) continue;
                    queued[j] = true;
                    queue.Enqueue(j);
                }
            }
        }

        // How far a brick leans out, by those it touches: over the one under it, over all of those together, or from the side.
        float LeanOf(int i)
        {
            float least = Nowhere, most = 0f, top = float.NegativeInfinity;
            Vector2 from = Vector2.one * float.PositiveInfinity, to = Vector2.one * float.NegativeInfinity;
            var own = box[i];
            for (int k = start[i]; k < start[i + 1]; k++)
            {
                int j = other[k];
                if (side[k] == Side.Above || !Stands(j)) continue;
                var its = box[j];
                if (side[k] == Side.Beside)
                {
                    Vector3 way = own.center - its.center;
                    least = Mathf.Min(least, lean[j] + new Vector2(way.x, way.z).magnitude);
                    continue;
                }

                Vector2 low = Vector2.Max(Flat(own.min), Flat(its.min)), high = Vector2.Min(Flat(own.max), Flat(its.max));
                least = Mathf.Min(least, Over(own, low, high, lean[j], its.center.y));
                from = Vector2.Min(from, low);
                to = Vector2.Max(to, high);
                most = Mathf.Max(most, lean[j]);
                top = Mathf.Max(top, its.center.y);
            }

            return float.IsInfinity(top) ? least : Mathf.Min(least, Over(own, from, to, most, top));
        }

        // By how much more it stands out over one end of what it rests on than over the other: nothing for a brick on two, or a beam on
        // both its ends. A course may stand out over the one below it by its own height.
        static float Over(Bounds own, Vector2 from, Vector2 to, float leans, float below) =>
            Mathf.Max(0f, leans + (2f * Flat(own.center) - from - to).magnitude - Mathf.Max(0f, own.center.y - below));

        static Vector2 Flat(Vector3 at) => new(at.x, at.z);
    }
}
