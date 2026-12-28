// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What the parts of a baked building carry, with some of them taken away: worked out by the very code that does it in play, on
    /// a copy of the building that is never in play itself.
    /// </summary>
    sealed class LoadTrial : System.IDisposable
    {
        readonly BakedStructure structure;
        readonly HashSet<int> gone;
        readonly List<int> falls = new();

        /// <summary>Initializes a new instance of the <see cref="LoadTrial"/> class, and works out its loads.</summary>
        /// <param name="copy">The copy, set as the building is. The caller takes it away again after <see cref="Dispose"/>.</param>
        /// <param name="gone">Elements that are taken away from the start.</param>
        internal LoadTrial(BakedBuilding copy, IEnumerable<int> gone)
        {
            Copy = copy;
            structure = copy.structure;
            this.gone = new HashSet<int>(gone);
            copy.BeginPreview();
            Work();
        }

        /// <summary>The copy the loads are those of.</summary>
        internal BakedBuilding Copy { get; }
        /// <summary>The elements taken away.</summary>
        internal IReadOnlyCollection<int> Gone => gone;
        /// <summary>The elements that nothing holds up without them.</summary>
        internal IReadOnlyList<int> Falls => falls;
        /// <summary>The hardest pressed or bent part, as a share of what it can take.</summary>
        internal float Worst { get; private set; }
        /// <summary>Its name.</summary>
        internal string WorstName { get; private set; } = "";
        /// <summary>How many parts carry more than they can.</summary>
        internal int Over { get; private set; }

        /// <summary>Takes an element away, or puts it back.</summary>
        internal void Toggle(int element)
        {
            if (!gone.Remove(element)) gone.Add(element);
            Work();
        }

        /// <summary>Puts everything back.</summary>
        internal void Whole()
        {
            gone.Clear();
            Work();
        }

        /// <summary>No more is worked out.</summary>
        public void Dispose() { if (Copy) Copy.EndPreview(); }

        void Work()
        {
            Copy.PreviewWithout(gone, falls);
            Worst = 0f; Over = 0; WorstName = "";
            for (int m = 0; m < structure.elements.Length; m++)
            {
                if (!Copy.strainer.TryStrainOf(m, out float carries)) continue;
                if (carries > 1f) Over++;
                if (carries <= Worst) continue;
                Worst = carries;
                WorstName = structure.elements[m].name;
            }
        }

        /// <summary>The nearest element a ray meets, taken away or not, or -1.</summary>
        /// <param name="ray">The ray, in the building's own space.</param>
        internal int Under(Ray ray)
        {
            int nearest = -1;
            float least = float.MaxValue;
            for (int m = 0; m < structure.elements.Length; m++)
            {
                // (Glass is looked through: what stands behind it is what carries.)
                if (structure.physical[structure.shapes[structure.elements[m].shape].physical] is { behaviour: BreakBehaviour.Glass }) continue;
                if (!structure.elements[m].bounds.IntersectRay(ray, out float far) || far >= least) continue;
                least = far;
                nearest = m;
            }
            return nearest;
        }

        /// <summary>What came of it, in a sentence or two.</summary>
        internal string Text()
        {
            string hardest = WorstName.Length > 0 ? $"Hardest worked: {WorstName}, at {Worst * 100f:0}% of what it can take." : "Nothing is left standing.";
            if (gone.Count == 0) return Over > 0 ? $"{hardest} It is over its limit before anything is broken: raise Safety." : hardest;
            string without = $"Without {gone.Count} {(gone.Count == 1 ? "part" : "parts")}: ";
            string fall = falls.Count > 0 ? $"{falls.Count} more fall at once. " : "";
            return without + fall + (Over > 0 ? $"{Over} carry more than they can and give way first. {hardest}" : $"the rest holds. {hardest}");
        }
    }
}
