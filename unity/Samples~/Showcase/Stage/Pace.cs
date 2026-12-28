using System.Collections.Generic;
using System.Linq;

namespace Rupture.Showcase
{
    /// <summary>How long each frame of a run took, and what that says.</summary>
    sealed class Pace
    {
        readonly List<(float ms, int step)> took = new();

        /// <summary>A frame is over.</summary>
        /// <param name="seconds">How long it took.</param>
        /// <param name="step">The physics step it was in.</param>
        internal void Add(float seconds, int step) => took.Add((seconds * 1000f, step));

        /// <summary>In a line: the middle one, what 1 in 20 and 1 in 100 took at least, and the longest with when they were.</summary>
        public override string ToString()
        {
            if (took.Count == 0) return "no frames";
            var all = took.OrderBy(one => one.ms).ToArray();
            float At(float share) => all[(int)(share * (all.Length - 1))].ms;
            string worst = string.Join(", ", all.Reverse().Take(6).Select(one => $"{one.ms:0} ms in step {one.step}"));
            return $"{all.Length} frames, {At(0.5f):0.0} ms in the middle, 1 in 20 over {At(0.95f):0.0} ms, 1 in 100 over {At(0.99f):0.0} ms, longest {worst}";
        }
    }
}
