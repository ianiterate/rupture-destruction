using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>
/// Keeps hold of Rupture's own resources in C# for as long as the game uses them. Nothing else may: then .NET clears its half of one away while Godot still
/// has the other, and when Godot 4.8 hands that out again at the same moment it finds no C# half ("gchandle.is_released", "Handle is not initialized").
/// One that nobody uses for a while is let go of for good: it loses its path first, so that loading that path again makes a new one.
/// </summary>
static class Kept
{
    const ulong Look = 2000, Unused = 30000;       // ms: how often it looks, and how long one is unused before it goes

    sealed class One
    {
        internal Resource It { get; init; }
        internal ulong Since { get; set; }      // when it was first seen unused; 0: it is used
    }

    static readonly List<One> all = new();
    static ulong looked;

    /// <summary>How many it holds now.</summary>
    internal static int Count { get { lock (all) return all.Count; } }

    /// <summary>A new one, as it is made. (That can be on a thread that loads.) In the editor none is held: it reloads the scripts.</summary>
    /// <param name="made">It.</param>
    internal static void Add(Resource made)
    {
        if (Engine.IsEditorHint()) return;
        lock (all) all.Add(new One { It = made });
    }

    /// <summary>In a frame: now and then it looks which are used no more.</summary>
    /// <param name="now">The time, ms.</param>
    internal static void Frame(ulong now)
    {
        if (now - looked < Look) return;
        looked = now;
        lock (all) all.RemoveAll(one => Goes(one, now));
    }

    static bool Goes(One one, ulong now)
    {
        if (!GodotObject.IsInstanceValid(one.It)) return true;
        // (The one reference is C#'s own.)
        if (one.It.GetReferenceCount() > 1) { one.Since = 0; return false; }
        if (one.Since == 0) one.Since = now;
        if (now - one.Since < Unused) return false;
        one.It.ResourcePath = string.Empty;
        return true;
    }

    /// <summary>The game ends.</summary>
    internal static void Forget()
    {
        lock (all) all.Clear();
    }
}
