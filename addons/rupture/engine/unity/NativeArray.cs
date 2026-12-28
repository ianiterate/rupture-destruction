using System;

namespace Unity.Collections;

public enum Allocator { Temp, TempJob, Persistent }

public enum NativeArrayOptions { UninitializedMemory, ClearMemory }

public struct NativeArray<T> : IDisposable
    where T : struct
{
    T[] a;
    public NativeArray(int n, Allocator _, NativeArrayOptions __ = default) => a = new T[n];
    public NativeArray(T[] from, Allocator _) => a = (T[])from.Clone();
    public NativeArray(NativeArray<T> from, Allocator _) => a = from.ToArray();
    public readonly bool IsCreated => a != null;
    public readonly int Length => a?.Length ?? 0;
    public T this[int i] { readonly get => a[i]; set => a[i] = value; }
    public void Dispose() => a = null;
    public readonly System.Collections.Generic.IEnumerator<T> GetEnumerator() => ((System.Collections.Generic.IEnumerable<T>)a).GetEnumerator();
    public readonly void CopyFrom(NativeArray<T> from) => CopyFrom(from.a);
    public readonly void CopyFrom(T[] from) => Array.Copy(from, a, a.Length);
    public readonly T[] ToArray() => (T[])a.Clone();
    public readonly T[] Raw => a;
    public static void Copy(NativeArray<T> f, NativeArray<T> t) => Copy(f, t, f.Length);
    public static void Copy(NativeArray<T> f, NativeArray<T> t, int n) => Array.Copy(f.a, t.a, n);
    public static void Copy(NativeArray<T> f, int fi, NativeArray<T> t, int ti, int n) => Array.Copy(f.a, fi, t.a, ti, n);
}
