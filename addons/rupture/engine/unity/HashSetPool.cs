using System;
using System.Collections.Generic;

namespace UnityEngine.Pool;

public static class HashSetPool<T>
{
    static readonly Stack<HashSet<T>> spare = new();

    public static Kept Get(out HashSet<T> set)
    {
        set = spare.Count > 0 ? spare.Pop() : new HashSet<T>();
        return new Kept(set);
    }

    public readonly struct Kept : IDisposable
    {
        readonly HashSet<T> set;
        internal Kept(HashSet<T> set) => this.set = set;
        public void Dispose() { set.Clear(); spare.Push(set); }
    }
}
