// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture
{
    /// <summary>
    /// How much of the strength of some parts fields have left. A field takes its share once each time it is fired, however long
    /// it stays; two of them take theirs one of what the other has left.
    /// </summary>
    sealed class Weakening
    {
        sealed class Taken
        {
            internal RuptureField field;
            internal int firing;
            internal float[] most;      // per part, the largest share it took in this firing
        }

        readonly int count;
        readonly List<Taken> taken = new();
        float[] left;

        /// <summary>Initializes a new instance of the <see cref="Weakening"/> class.</summary>
        /// <param name="count">How many parts there are.</param>
        internal Weakening(int count) => this.count = count;

        /// <summary>Whether every part is as strong as it was.</summary>
        internal bool IsNone => left == null;

        /// <summary>The share of its strength that a part still has.</summary>
        internal float Left(int part) => left == null ? 1f : left[part];

        /// <summary>What a field has taken from each part since it was last fired: to be handed to <see cref="Take"/>.</summary>
        internal float[] By(RuptureField field)
        {
            taken.RemoveAll(t => !t.field);
            var one = taken.Find(t => t.field == field);
            if (one == null)
            {
                one = new Taken { field = field, firing = field.Firing, most = new float[count] };
                taken.Add(one);
            }

            if (one.firing == field.Firing) return one.most;
            one.firing = field.Firing;
            System.Array.Clear(one.most, 0, count);
            return one.most;
        }

        /// <summary>A field takes a share of the strength of a part. No more than what it had taken already: nothing.</summary>
        /// <param name="by">What the field has taken (see <see cref="By"/>).</param>
        /// <param name="part">The part.</param>
        /// <param name="share">The share, 0 to 1.</param>
        /// <returns>Whether the part is weaker now.</returns>
        internal bool Take(float[] by, int part, float share)
        {
            if (share <= by[part]) return false;
            if (left == null)
            {
                left = new float[count];
                System.Array.Fill(left, 1f);
            }

            left[part] *= (1f - share) / (1f - by[part]);
            by[part] = share;
            return true;
        }

        /// <summary>Every part is as strong as it was.</summary>
        internal void Forget()
        {
            left = null;
            taken.Clear();
        }
    }
}
