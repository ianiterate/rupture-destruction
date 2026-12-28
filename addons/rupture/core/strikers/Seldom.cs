// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;

namespace Rupture
{
    /// <summary>Something that costs a search and rarely changes: it is looked up at most once a second, and afresh in a new round.</summary>
    /// <typeparam name="T">What is looked up.</typeparam>
    sealed class Seldom<T>
    {
        const float Lasts = 1f;         // s

        readonly Func<T> find;
        T found;
        float until;
        int round = -1;

        /// <summary>Initializes a new instance of the <see cref="Seldom{T}"/> class.</summary>
        /// <param name="find">Looks it up.</param>
        internal Seldom(Func<T> find) => this.find = find;

        /// <summary>What was found, not more than a second ago.</summary>
        internal T Value
        {
            get
            {
                if (round == RuptureWorld.Round && RuptureWorld.Now < until) return found;
                round = RuptureWorld.Round;
                until = RuptureWorld.Now + Lasts;
                return found = find();
            }
        }
    }
}
