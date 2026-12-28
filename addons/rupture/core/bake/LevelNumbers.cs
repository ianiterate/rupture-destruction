// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Editor
{
    /// <summary>Numbers for the storeys and rooms of a building.</summary>
    static class LevelNumbers
    {
        /// <summary>Renumbers from 0 on in the same order, so that no number is left out.</summary>
        /// <param name="numbers">The numbers, which are changed.</param>
        /// <returns>How many there are.</returns>
        internal static int Close(int[] numbers)
        {
            var used = new SortedSet<int>(numbers);
            var closed = new Dictionary<int, int>();
            foreach (int number in used) closed[number] = closed.Count;
            for (int i = 0; i < numbers.Length; i++) numbers[i] = closed[numbers[i]];
            return closed.Count;
        }
    }
}
