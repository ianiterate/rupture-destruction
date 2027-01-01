// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Rupture.Baked;

namespace Rupture.Editor
{
    /// <summary>How much brick a baked building has, and so whether <see cref="BakedBuilding.looseBricksFall"/> can cost it a slow frame.</summary>
    sealed class BrickCount
    {
        // Measured: some 700 let go at once are not seen in the frame time, 1,800 are.
        const int Fine = 700;

        /// <summary>How many pieces follow the rule.</summary>
        internal int Pieces { get; private set; }

        /// <summary>The most of them that are joined to each other: no more than these can come down in one go.</summary>
        internal int Together { get; private set; }

        /// <summary>Counts the brick of a building.</summary>
        /// <param name="baked">The building as baked.</param>
        /// <returns>How much there is.</returns>
        internal static BrickCount Of(BakedStructure baked)
        {
            var count = new BrickCount();
            var group = new int[baked.pieceCount];      // the piece that stands for all it is joined to; -1: no brick
            for (int g = 0; g < group.Length; g++) group[g] = -1;
            for (int m = 0; m < baked.elements.Length; m++)
            {
                var matter = baked.physical[baked.shapes[baked.elements[m].shape].physical];
                if (!matter || matter.behaviour != BreakBehaviour.Masonry || BrickRest.Spans(baked.elements[m].bounds)) continue;
                var (first, end) = baked.PiecesOf(m);
                for (int g = first; g < end; g++) group[g] = g;
                count.Pieces += end - first;
            }

            foreach (var e in baked.elements) foreach (var l in baked.shapes[e.shape].links) Join(group, e.firstPiece + l.a, e.firstPiece + l.b);
            foreach (var l in baked.links) if (l.b >= 0) Join(group, l.a, l.b);
            var size = new int[group.Length];
            for (int g = 0; g < group.Length; g++)
                if (group[g] >= 0) count.Together = System.Math.Max(count.Together, ++size[First(group, g)]);
            return count;
        }

        /// <summary>What it says under the setting.</summary>
        internal string Describe()
        {
            if (Pieces == 0) return "This building has no walls of brick (a Masonry material), so these two do nothing.";
            string says = $"This building has {Pieces:N0} pieces of brick, and the largest stretch of brick is {Together:N0} pieces. That is the most Loose Bricks Fall can bring down in one moment. ";
            return says + (Together <= Fine ? "So few do not make a slow frame." : "So many can make a slow frame: 1,844 at once took 27 ms on an Apple M5 Pro. Measure it, or switch it off.");
        }

        static void Join(int[] group, int a, int b)
        {
            if (group[a] < 0 || group[b] < 0) return;
            a = First(group, a);
            b = First(group, b);
            if (a != b) group[b] = a;
        }

        static int First(int[] group, int g)
        {
            while (group[g] != g) g = group[g] = group[group[g]];
            return g;
        }
    }
}
