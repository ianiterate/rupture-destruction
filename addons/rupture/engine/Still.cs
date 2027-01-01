using System;
using System.Runtime.InteropServices;

namespace UnityEngine;

/// <summary>
/// Holds something of Godot's still for as long as it is used, and then lets go of it. Godot 4.8 hands its own code the address of what is inside a list
/// or a dictionary in C#, and .NET's garbage collector may move that meanwhile: then Godot reads and writes where it no longer is, and once in very many
/// times the game ends there. What is held does not move.
/// </summary>
/// <typeparam name="T">A list or a dictionary of Godot's.</typeparam>
readonly struct Still<T> : IDisposable
    where T : class, IDisposable
{
    readonly PinnedGCHandle<T> hold;

    /// <summary>Initializes a new instance of the <see cref="Still{T}"/> struct: it holds from now on.</summary>
    /// <param name="it">What to hold, and to let go of at the end.</param>
    internal Still(T it) => hold = new PinnedGCHandle<T>(it);

    /// <summary>What is held.</summary>
    internal T It => hold.Target;

    /// <inheritdoc />
    public void Dispose()
    {
        hold.Target.Dispose();
        hold.Dispose();
    }
}
