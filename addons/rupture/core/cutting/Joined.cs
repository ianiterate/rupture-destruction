// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Numbered things that are joined two by two, and which of them hang together in the end.</summary>
    sealed class Joined
    {
        readonly List<int> root;   // for each another one of its group, or itself: the group goes by that one's number

        /// <summary>Initializes a new instance of the <see cref="Joined"/> class.</summary>
        /// <param name="count">How many there are to begin with, each by itself.</param>
        /// <param name="room">For how many room is made.</param>
        internal Joined(int count, int room = 0)
        {
            root = new List<int>(Mathf.Max(count, room));
            for (int i = 0; i < count; i++) root.Add(i);
        }

        /// <summary>How many there are.</summary>
        internal int Count => root.Count;

        /// <summary>One more, by itself.</summary>
        /// <returns>Its number.</returns>
        internal int Add()
        {
            root.Add(root.Count);
            return root.Count - 1;
        }

        /// <summary>The group that one is in.</summary>
        /// <param name="i">Its number.</param>
        /// <returns>The number the group goes by.</returns>
        internal int GroupOf(int i)
        {
            while (root[i] != i) i = root[i] = root[root[i]];
            return i;
        }

        /// <summary>Joins two groups. They go by the number of the second.</summary>
        /// <param name="one">One of the first group.</param>
        /// <param name="to">One of the second.</param>
        internal void Join(int one, int to) => root[GroupOf(one)] = GroupOf(to);
    }
}
