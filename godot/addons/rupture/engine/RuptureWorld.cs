using UnityEngine;

namespace Rupture;

/// <summary>
/// The physics world the level lives in, and its time. With a RuptureRepeat in the level that is a new world every round, so that the same
/// blows bring the same collapse; without one it is the game's own, which goes on.
/// </summary>
static class RuptureWorld
{
    static RuptureRepeat keeper;
    static double elapsed;      // since the round began
    static bool renew;      // the level was put back since the last step

    /// <summary>What is asked where things are.</summary>
    internal static PhysicsScene Physics => default;

    /// <summary>Whether this level asks for repeats: only then does anything keep its time by them.</summary>
    internal static bool Repeats => keeper != null;

    /// <summary>The time by which whatever acts in the physics steps goes: with repeats since the level was last new, else the game's.</summary>
    internal static float Now => Repeats ? (float)elapsed : Time.time;

    /// <summary>Another number whenever the level is new: what remembers a moment of <see cref="Now"/> forgets it then.</summary>
    internal static int Round { get; private set; }

    /// <summary>Takes an object into it.</summary>
    /// <param name="made">The object.</param>
    internal static void Adopt(GameObject made)
    {
        // (Here all is in the one world there is.)
    }

    /// <summary>Asks for a new world at the start of the next physics step. Without a RuptureRepeat nothing happens.</summary>
    internal static void Renew() => renew = Repeats;

    /// <summary>A level has rounds from here on. False: it has already.</summary>
    internal static bool Keep(RuptureRepeat by)
    {
        if (Repeats) return keeper == by;
        keeper = by;
        renew = true;
        return true;
    }

    /// <summary>It has none any more.</summary>
    internal static void Leave(RuptureRepeat by)
    {
        if (keeper != by) return;
        keeper = null;
        renew = false;
        Round++;        // (what remembers a moment of Now forgets it)
    }

    /// <summary>A physics step begins.</summary>
    /// <returns>Who is to make a new world for it; null: it goes on in the one there is.</returns>
    internal static RuptureRepeat Begin()
    {
        if (!Repeats) return null;
        bool anew = renew;
        renew = false;
        if (anew) { elapsed = 0.0; Round++; }
        elapsed += Time.fixedDeltaTime;
        return anew ? keeper : null;
    }
}
