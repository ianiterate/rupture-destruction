using System;
using System.Collections.Generic;

namespace UnityEngine.Pool;

public static class ListPool<T>
{
    static readonly Stack<List<T>> spare = new();

    public static List<T> Get() => spare.Count > 0 ? spare.Pop() : new List<T>();

    public static Kept Get(out List<T> list)
    {
        list = Get();
        return new Kept(list);
    }

    public static void Release(List<T> list) { list.Clear(); spare.Push(list); }

    public readonly struct Kept : IDisposable
    {
        readonly List<T> list;
        internal Kept(List<T> list) => this.list = list;
        public void Dispose() => Release(list);
    }
}
