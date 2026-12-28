// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture
{
    /// <summary>The things in the scene that can be asked one question, each once and in the order they came.</summary>
    /// <typeparam name="T">What they have in common.</typeparam>
    sealed class Targets<T>
        where T : class
    {
        readonly List<T> here = new();
        readonly HashSet<T> known = new();

        /// <summary>All that are here now. To ask them, take a copy first: what is asked may switch itself or others off.</summary>
        internal IReadOnlyList<T> All => here;

        /// <summary>Makes one known. Nothing happens if it is already.</summary>
        /// <param name="one">What comes, or null.</param>
        internal void Add(T one)
        {
            if (one != null && known.Add(one)) here.Add(one);
        }

        /// <summary>Forgets one.</summary>
        /// <param name="one">What goes, or null.</param>
        internal void Remove(T one)
        {
            if (one != null && known.Remove(one)) here.Remove(one);
        }

        /// <summary>Forgets all of them.</summary>
        internal void Clear()
        {
            here.Clear();
            known.Clear();
        }

        /// <summary>Whether something is no longer there: a component or an object that was destroyed.</summary>
        /// <param name="one">Something that was here.</param>
        /// <returns>True if it can no longer be asked.</returns>
        internal static bool Gone(T one) => one is UnityEngine.Object unity && !unity;
    }
}
