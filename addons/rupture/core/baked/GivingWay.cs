// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// How a storey of a baked building goes: from the side that was hurt inwards, over a moment, and not everywhere at once.
    /// The same for the underside of a part that lands: from where it struck outwards.
    /// </summary>
    sealed class GivingWay
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly Dice cracks;
        readonly BuildingPieces pieces;
        readonly BuildingLevels levels;
        readonly BuildingBodies bodies;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;

        /// <summary>One storey, or one underside, on its way out: its pieces in the order they go, and when each is due.</summary>
        internal sealed class Failing
        {
            public int level = -1;      // the level it is, or -1: the underside of a falling part
            public readonly List<(int piece, float at)> pieces = new();
            public int next;
            public float cutAt;         // when what stands above comes off
            public bool cut;
            public Vector3 lean, velocity;
            public float leanHeight;
        }

        const float CutAfter = 0.55f;       // the share of the time after which the rest no longer holds what is above
        const float Raggedness = 0.3f;      // how uneven the front is, as a share of the whole
        /// <summary>Those on their way out.</summary>
        internal readonly List<Failing> failing = new();
        readonly List<int> dueNow = new();
        readonly Dictionary<int, bool> torn = new();

        /// <summary>Initializes a new instance of the <see cref="GivingWay"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal GivingWay(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            cracks = building.cracks;
            pieces = building.pieces;
            levels = building.levels;
            bodies = building.bodies;
            connectivity = building.connectivity;
            breaker = building.breaker;
        }

        /// <summary>None is on its way out any more.</summary>
        internal void Forget() => failing.Clear();

        /// <summary>One storey after another: the next is not judged before this one has let go of what it carried.</summary>
        internal bool StoreyGoing => failing.Exists(f => f.level >= 0 && !f.cut);

        /// <summary>Queues pieces to go, those furthest along a direction first (in the building's own space).</summary>
        internal Failing GiveWay(List<int> going, Vector3 from, Vector3 towards, bool round, float seconds, Vector3 velocity)
        {
            Failing f = new Failing { velocity = velocity };
            float low = float.MaxValue, high = float.MinValue;
            var order = new List<(int piece, float at)>(going.Count);
            foreach (int g in going)
            {
                Vector3 d = pieces.centre[g] - from;
                float far = round ? d.magnitude : Vector3.Dot(d, towards);
                low = Mathf.Min(low, far);
                high = Mathf.Max(high, far);
                order.Add((g, far));
            }
            float span = Mathf.Max(0.01f, high - low), start = building.Clock;
            foreach (var (piece, far) in order)
            {
                float share = Mathf.Lerp((far - low) / span, cracks.Next(), Raggedness);
                f.pieces.Add((piece, start + share * seconds));
            }
            f.pieces.Sort((a, b) =>
            {
                int byTime = a.at.CompareTo(b.at);
                return byTime != 0 ? byTime : a.piece.CompareTo(b.piece);
            });
            f.cutAt = start + seconds * CutAfter;
            failing.Add(f);
            return f;
        }

        /// <summary>Adds to the pieces of a storey that goes what is torn out above and below it: whole elements, likelier the nearer the wound.</summary>
        internal void TearEdges(List<int> crushed, int level, Vector3 middle, Vector3 hurt)
        {
            if (building.raggedBreak <= 0f || crushed.Count == 0) return;
            float half = 0.01f;
            foreach (int g in crushed) half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(pieces.centre[g] - middle, hurt)));
            torn.Clear();
            for (int g = 0; g < pieces.state.Length; g++)
            {
                if (pieces.state[g] != Standing || pieces.grounded[g] || Mathf.Abs(levels.of[g] - level) != 1) continue;
                int m = pieces.elementOf[g];
                if (!torn.TryGetValue(m, out bool goes))
                {
                    float near = Mathf.Clamp01(0.5f + 0.5f * Vector3.Dot(structure.elements[m].bounds.center - middle, hurt) / half);
                    torn[m] = goes = cracks.Next() < building.raggedBreak * near * near;
                }
                if (goes) crushed.Add(g);
            }
        }

        /// <summary>What is due by now goes.</summary>
        internal void Step()
        {
            float now = building.Clock;
            for (int i = failing.Count - 1; i >= 0; i--)
            {
                Failing f = failing[i];
                if (!f.cut && f.level >= 0 && now >= f.cutAt) CutLevel(f);
                Vector3 middle = TakeDue(f, now);
                if (dueNow.Count > 0)
                {
                    var how = Loosening.Crushed(f.velocity);
                    how.together = f.pieces.Count;
                    // (Told of at one of the pieces. The middle of them all is empty air inside the building, and no dust was seen to come from it.)
                    breaker.Loosen(dueNow, middle / dueNow.Count, how, f.velocity, Mathf.Max(1, Mathf.RoundToInt(building.crunch * (float)dueNow.Count / how.together)), PlaceOf(dueNow[dueNow.Count / 2]));
                }

                if (f.next >= f.pieces.Count && (f.cut || f.level < 0)) failing.RemoveAt(i);
            }
        }

        // The pieces whose time has come, into `dueNow`. Returns where they are, all added together.
        Vector3 TakeDue(Failing f, float now)
        {
            dueNow.Clear();
            Vector3 middle = Vector3.zero;
            for (; f.next < f.pieces.Count && f.pieces[f.next].at <= now; f.next++)
            {
                int g = f.pieces[f.next].piece, rides = pieces.state[g];
                // Gone meanwhile, or flying on its own already: nothing left to give way.
                if (rides == Gone || (rides != Standing && bodies.all[rides].elements.Count == 0 && bodies.all[rides].pieces.Count <= 1)) continue;
                dueNow.Add(g);
                middle += PlaceOf(g);
            }

            return middle;
        }

        // Where a piece is now, in the world: it stands, or rides a part.
        Vector3 PlaceOf(int g) => (pieces.state[g] >= 0 ? bodies.all[pieces.state[g]].transform : transform).TransformPoint(pieces.centre[g]);

        // The rest of a storey lets go of what is above it, which starts to turn over the side it has lost.
        void CutLevel(Failing f)
        {
            f.cut = true;
            pieces.supportDirty = true;
            foreach (int i in levels.across[f.level]) connectivity.CutJoint(i);
            connectivity.pendingLean = f.lean;
            connectivity.pendingLeanHeight = f.leanHeight;
        }
    }
}
