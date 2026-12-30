using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UnityEngine;

/// <summary>
/// One of the lists a mesh is made of: its points, or what goes with each. That of a mesh that is filled again and again is kept in
/// borrowed memory, which it gives back in the end: new memory for each filling is what makes the garbage collector hold up a frame.
/// </summary>
/// <typeparam name="T">What is in it.</typeparam>
struct MeshValues<T>
{
    T[] kept;
    bool isBorrowed;

    /// <summary>How many there are.</summary>
    internal int Count { get; private set; }

    /// <summary>They are in here from the start, and there may be old ones after the last: read no further than <see cref="Count"/>, and keep hold of it no longer than the mesh stays as it is.</summary>
    internal readonly T[] Kept => kept ?? Array.Empty<T>();

    /// <summary>They themselves.</summary>
    internal readonly Span<T> Span => new(kept, 0, Count);

    /// <summary>A list of just those: its own, unless that is borrowed.</summary>
    internal readonly T[] Exact => isBorrowed ? Span.ToArray() : Kept;

    /// <summary>These are its own from now on.</summary>
    /// <param name="all">All of them.</param>
    internal void Set(T[] all)
    {
        GiveBack();
        kept = all;
        Count = all?.Length ?? 0;
    }

    /// <summary>It is filled with a copy of these.</summary>
    /// <param name="all">All of them.</param>
    /// <param name="borrow">Whether it will be filled again and again.</param>
    internal void Fill(ReadOnlySpan<T> all, bool borrow)
    {
        if (!borrow)
        {
            Set(all.ToArray());
            return;
        }

        if (!isBorrowed || kept.Length < all.Length)
        {
            GiveBack();
            kept = ArrayPool<T>.Shared.Rent(all.Length);
            isBorrowed = true;
        }

        Count = all.Length;
        all.CopyTo(kept);
    }

    /// <summary>It is filled with a copy of these.</summary>
    /// <param name="all">All of them.</param>
    /// <param name="borrow">Whether it will be filled again and again.</param>
    internal void Fill(List<T> all, bool borrow) => Fill(CollectionsMarshal.AsSpan(all), borrow);

    /// <summary>There are none in it. (What is borrowed is kept for the next filling.)</summary>
    internal void Clear()
    {
        if (!isBorrowed) kept = null;
        Count = 0;
    }

    /// <summary>There are none in it, and what was borrowed is for others.</summary>
    internal void GiveBack()
    {
        if (isBorrowed) ArrayPool<T>.Shared.Return(kept);
        isBorrowed = false;
        kept = null;
        Count = 0;
    }
}
