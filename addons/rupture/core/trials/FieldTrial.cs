// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What fields do to a baked building before the game plays: worked out by the very code that does it in play, on a copy of the
    /// building that is never in play itself. Each part is judged as it stands, whole: what falls once others are gone is not shown.
    /// </summary>
    sealed class FieldTrial : System.IDisposable
    {
        readonly BakedStructure structure;
        float[] shares;

        /// <summary>Initializes a new instance of the <see cref="FieldTrial"/> class.</summary>
        /// <param name="copy">The copy, set as the building is and standing where it does. The caller takes it away again after <see cref="Dispose"/>.</param>
        internal FieldTrial(BakedBuilding copy)
        {
            Copy = copy;
            structure = copy.structure;
            copy.BeginPreview();
        }

        /// <summary>The copy.</summary>
        internal BakedBuilding Copy { get; }
        /// <summary>How many parts are damaged so far that they break.</summary>
        internal int Broken { get; private set; }
        /// <summary>How many others carry more than they can.</summary>
        internal int Over { get; private set; }
        /// <summary>What the part that has it worst has got, as a share of what it can take.</summary>
        internal float Worst { get; private set; }
        /// <summary>Its name.</summary>
        internal string WorstName { get; private set; } = "";

        /// <summary>What a part has got, as a share of what it can take: at 1 it breaks or gives way.</summary>
        internal float ShareOf(int element) => shares == null ? 0f : shares[element];

        /// <summary>All parts, those that break after the others: drawn in this order what breaks lies over the rest, and shows red instead of mixed with what is round it.</summary>
        internal IEnumerable<int> BreakingLast => Enumerable.Range(0, structure.elements.Length).OrderBy(element => ShareOf(element) >= 1f);

        /// <summary>Works out what the fields have done by some time after they began.</summary>
        /// <param name="by">The fields.</param>
        /// <param name="seconds">How long they act.</param>
        internal void Work(IReadOnlyList<RuptureField> by, float seconds)
        {
            Copy.PreviewIn(by, seconds);
            shares ??= new float[structure.elements.Length];
            Broken = Over = 0; Worst = 0f; WorstName = "";
            for (int m = 0; m < shares.Length; m++)
            {
                var (damage, left) = Look(m);
                // (With Strain off nothing says what each part carries: then it is what it was made for.)
                float carries = Copy.strainer.TryStrainOf(m, out float strain) ? strain : 1f / (Copy.safety * Mathf.Max(1e-3f, left));
                shares[m] = Mathf.Max(damage, carries);
                if (damage >= 1f) Broken++;
                else if (carries > 1f) Over++;
                if (shares[m] <= Worst) continue;
                Worst = shares[m];
                WorstName = structure.elements[m].name;
            }
        }

        // The most damage any piece of it has, and the least strength.
        (float damage, float left) Look(int element)
        {
            float damage = 0f, left = 1f;
            var (first, end) = structure.PiecesOf(element);
            for (int g = first; g < end; g++)
            {
                damage = Mathf.Max(damage, Copy.damage.ShareOf(g));
                left = Mathf.Min(left, Copy.strength.Of(g));
            }

            return (damage, left);
        }

        /// <summary>What came of it, in a sentence.</summary>
        /// <param name="name">What the building is called.</param>
        internal string Text(string name)
        {
            if (Broken == 0 && Over == 0) return $"{name} holds. Hardest worked: {WorstName}, at {Worst * 100f:0}% of what it can take.";
            string of = $"{name}: {(Broken > 0 ? Broken : Over)} of {shares.Length} parts";
            if (Broken == 0) return $"{of} must carry more than they can, and give way.";
            return Over == 0 ? $"{of} break." : $"{of} break, and {Over} more must carry more than they can.";
        }

        /// <summary>No more is worked out.</summary>
        public void Dispose() { if (Copy) Copy.EndPreview(); }
    }
}
