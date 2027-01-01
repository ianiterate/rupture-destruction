// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// With <see cref="BakedBuilding.looseBricksFall"/>: which pieces of brick in a baked building rest on something. The others fall, also
    /// where they still touch what stands.
    /// </summary>
    sealed class BrickRest
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        MasonrySupport support;     // null: there is no brick in it
        bool[] there;
        bool isBuilt;

        // Of many buildings that come down together only one looks at its bricks in a physics step, but none waits longer than this.
        const int LongestWait = 4;
        static int lastLook = -1;
        int waited;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => lastLook = -1;

        /// <summary>Initializes a new instance of the <see cref="BrickRest"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BrickRest(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
        }

        /// <summary>Everything stands, as baked.</summary>
        internal void Stand()
        {
            support = null;
            isBuilt = false;
            waited = 0;
            if (building.looseBricksFall) Build();
        }

        /// <summary>Takes the mark off every standing piece that carries it and that nothing holds up.</summary>
        /// <param name="held">The mark of what is joined to the ground.</param>
        internal void Unmark(int held)
        {
            if (!building.looseBricksFall) return;
            if (!isBuilt) Build();
            if (support == null || IsToWait()) return;
            using var perf = RupturePerf.Measure("Baked.BrickRest");
            for (int g = 0; g < there.Length; g++) there[g] = pieces.state[g] == Standing && links.mark[g] == held;
            var stands = support.Standing(there);
            for (int g = 0; g < there.Length; g++) if (there[g] && !stands[g]) links.mark[g] = 0;
        }

        /// <summary>
        /// Whether something this large is a floor, a beam or a lintel. That spans a gap, which bricks laid on each other cannot do: whatever it is
        /// said to be made of, it holds on to all it touches.
        /// </summary>
        /// <param name="box">The box round it, y up.</param>
        internal static bool Spans(Bounds box)
        {
            const float Lintel = 0.35f;     // m, the highest that a beam in a brick wall usually is
            float high = box.size.y, wide = Mathf.Min(box.size.x, box.size.z), length = Mathf.Max(box.size.x, box.size.z);
            return high < 0.5f * wide || (high <= Lintel && length > 3f * high);
        }

        // Whether another building has looked in this step. This one then does so in a later one.
        bool IsToWait()
        {
            if (lastLook == BakedBuilding.Step && waited < LongestWait)
            {
                waited++;
                pieces.supportDirty = true;
                return true;
            }

            lastLook = BakedBuilding.Step;
            waited = 0;
            return false;
        }

        void Build()
        {
            isBuilt = true;
            int n = structure.pieceCount;
            var brick = new bool[n];
            bool any = false;
            for (int m = 0; m < structure.elements.Length; m++)
            {
                if (pieces.MatterOf(m).behaviour != BreakBehaviour.Masonry || Spans(structure.elements[m].bounds)) continue;
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) any = brick[g] = true;
            }

            if (!any) return;
            var box = new Bounds[n];
            for (int g = 0; g < n; g++) box[g] = Geometry.Across(pieces.Baked(g).bounds, structure.elements[pieces.elementOf[g]].toStructure);
            there = new bool[n];
            support = new MasonrySupport(box, links.start, links.other, pieces.grounded, brick, building.bricksStickOut);
        }
    }
}
