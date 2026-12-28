// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>A collapse on command: pieces of a baked building give way over some seconds, and what they leave unsupported falls by physics.</summary>
    sealed class OrderedCollapse
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PieceBreaker breaker;

        /// <summary>The pieces that are to give way, in their order. Null: it is not being brought down.</summary>
        internal List<int> collapsing;
        readonly List<int> yielding = new();
        int collapseAt;
        float collapseStart, collapseFor;
        bool autoCollapsed;

        /// <summary>Initializes a new instance of the <see cref="OrderedCollapse"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal OrderedCollapse(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            pieces = building.pieces;
            bodies = building.bodies;
            breaker = building.breaker;
        }

        /// <summary>Whether it is being brought down.</summary>
        internal bool IsComingDown => collapsing != null;

        /// <summary>Has that share of its standing pieces give way over so many seconds. Returns how many that are.</summary>
        internal int BringDown(float share, float seconds, CollapseOrder order, int seed)
        {
            var list = new List<int>();
            for (int g = 0; g < pieces.state.Length; g++)
                if (pieces.state[g] == Standing && !pieces.grounded[g]) list.Add(g);
            switch (order)
            {
                case CollapseOrder.WeakestFirst: list.Sort((x, y) => pieces.mass[x].CompareTo(pieces.mass[y])); break;
                case CollapseOrder.BottomUp: list.Sort((x, y) => pieces.centre[x].y.CompareTo(pieces.centre[y].y)); break;
                case CollapseOrder.TopDown: list.Sort((x, y) => pieces.centre[y].y.CompareTo(pieces.centre[x].y)); break;
                default:
                    var rng = new System.Random(seed);
                    for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
                    break;
            }
            int count = Mathf.RoundToInt(list.Count * Mathf.Clamp01(share));
            if (count < list.Count) list.RemoveRange(count, list.Count - count);
            if (count == 0) { collapsing = null; return 0; }
            collapsing = list; collapseAt = 0;
            collapseStart = building.Clock; collapseFor = Mathf.Max(0f, seconds);
            building.TellCollapseStarted();
            if (collapseFor <= 0f) Step();
            return count;
        }

        /// <summary>Those that have not given way yet stay.</summary>
        internal void Stop() => collapsing = null;

        /// <summary>It was never brought down.</summary>
        internal void Forget()
        {
            collapsing = null;
            autoCollapsed = false;
        }

        /// <summary>The pieces that are due by now give way.</summary>
        internal void Step()
        {
            if (collapsing == null)
            {
                if (building.collapseBelow <= 0f || pieces.StandingCount == 0 || building.StandingShare >= building.collapseBelow || autoCollapsed) return;
                autoCollapsed = true;
                BringDown(1f, building.collapseTime, building.collapseOrder, 0);
                return;
            }
            float t = collapseFor <= 0f ? 1f : Mathf.Clamp01((building.Clock - collapseStart) / collapseFor);
            int due = Mathf.CeilToInt(collapsing.Count * t);
            yielding.Clear();
            for (; collapseAt < due; collapseAt++)
            {
                int g = collapsing[collapseAt];
                // What the collapse has meanwhile cut off rides a falling part, and gives way all the same: left alone,
                // a low building would come off its footing in one stiff part and stand on its own stumps. Only what
                // is gone, or already flying on its own, is no longer the collapse's to free.
                int rides = pieces.state[g];
                if (rides == Gone) continue;
                if (rides != Standing && bodies.all[rides].elements.Count == 0 && bodies.all[rides].pieces.Count <= 1) continue;
                yielding.Add(g);
            }
            if (collapseAt >= collapsing.Count) collapsing = null;
            if (yielding.Count == 0) return;
            // (The dust comes from one of them, another each time: from the middle of them all it would hang in one ball.)
            breaker.Loosen(yielding, MiddleNow(yielding), Loosening.Overloaded, Vector3.down, Mathf.Min(building.crunch, 6), PlaceNow(yielding[yielding.Count / 2]));
        }

        // Where a piece is now, in the world: it stands, or rides a part that has fallen since.
        Vector3 PlaceNow(int g)
        {
            int rides = pieces.state[g];
            return (rides >= 0 ? bodies.all[rides].transform : transform).TransformPoint(pieces.centre[g]);
        }

        Vector3 MiddleNow(List<int> of)
        {
            Vector3 sum = Vector3.zero;
            foreach (int g in of) sum += PlaceNow(g);
            return sum / of.Count;
        }
    }
}
