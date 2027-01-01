// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;

namespace Rupture.Editor
{
    /// <summary>Floors, beams and lintels that are said to be of brick: the rule that brick rests on something (see <see cref="BakedBuilding.looseBricksFall"/>) leaves them out.</summary>
    static class BrickSpans
    {
        const int MostNamed = 5;

        /// <summary>One line that names them and says what to do, or null when there are none.</summary>
        /// <param name="baked">The building as baked.</param>
        /// <returns>The line, without the building's name.</returns>
        public static string Describe(BakedStructure baked)
        {
            var names = new List<string>();
            int all = 0;
            foreach (var e in baked.elements)
            {
                var matter = baked.physical[baked.shapes[e.shape].physical];
                if (!matter || matter.behaviour != BreakBehaviour.Masonry || !BrickRest.Spans(e.bounds)) continue;
                all++;
                if (names.Count < MostNamed) names.Add(e.name);
            }

            if (all == 0) return null;
            string more = all > names.Count ? $" and {all - names.Count} more" : "";
            return $"Loose Bricks Fall is on, and these floors, beams or lintels are of brick: {string.Join(", ", names)}{more}. Bricks cannot span a gap, so the rule leaves them out and they hang on as before. "
                + "Give them the material they are really of, and bake again.";
        }
    }
}
