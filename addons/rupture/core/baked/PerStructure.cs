// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;

namespace Rupture.Baked
{
    /// <summary>
    /// Something that is made once for a baked structure and used by all its copies in the scene: made for the first of them,
    /// and gone with the last.
    /// </summary>
    /// <typeparam name="T">What is shared.</typeparam>
    sealed class PerStructure<T>
        where T : class, IDisposable
    {
        sealed class Shared
        {
            public T made;
            public int users;
        }

        readonly Dictionary<BakedStructure, Shared> all = new();
        readonly Func<BakedStructure, T> make;

        /// <summary>Initializes a new instance of the <see cref="PerStructure{T}"/> class.</summary>
        /// <param name="make">Makes it, for the first that asks.</param>
        internal PerStructure(Func<BakedStructure, T> make) => this.make = make;

        /// <summary>What belongs to a structure. Each one that takes it gives it back.</summary>
        /// <param name="structure">The structure.</param>
        /// <returns>The same for every copy.</returns>
        internal T Take(BakedStructure structure)
        {
            if (!all.TryGetValue(structure, out var shared)) all[structure] = shared = new Shared { made = make(structure) };
            shared.users++;
            return shared.made;
        }

        /// <summary>Says that one of its users is done with it. The last one takes it away.</summary>
        /// <param name="structure">The structure it was taken for.</param>
        /// <param name="made">What was taken.</param>
        internal void Give(BakedStructure structure, T made)
        {
            // (Looked up by the reference it was taken with: the asset itself may be gone by now.)
            if (ReferenceEquals(structure, null) || !all.TryGetValue(structure, out var shared) || shared.made != made || --shared.users > 0) return;
            all.Remove(structure);
            made.Dispose();
        }

        /// <summary>Takes all of it away, used or not: play begins anew.</summary>
        internal void Clear()
        {
            foreach (var shared in all.Values) shared.made.Dispose();
            all.Clear();
        }
    }
}
