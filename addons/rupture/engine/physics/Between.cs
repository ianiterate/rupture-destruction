using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>
/// Shows what moves between two physics steps, as Godot does with a game's own nodes while its Physics Interpolation is on: the
/// screen has more frames than the physics has steps, and a piece that falls would go by jerks. A frame is drawn with every body on
/// its way from the step before to the last one, and then they are where the physics has them again.
/// </summary>
static class Between
{
    static List<Move> moved = new(), coming = new();
    static float share;     // of the way, in the last frame

    /// <summary>Whether the game asked for it.</summary>
    static bool IsWanted => Engine.GetMainLoop() is SceneTree { PhysicsInterpolation: true };

    /// <summary>The physics is about to move a body.</summary>
    internal static Move From(Transform body)
    {
        var move = new Move { Body = body };
        body.GetLocalPositionAndRotation(out move.WasAt, out move.WasTurned);
        return move;
    }

    /// <summary>It has moved it.</summary>
    internal static void To(Move move)
    {
        if (!IsWanted) return;
        move.Moves = move.Body.Moves;
        coming.Add(move);
    }

    /// <summary>A step begins, and what the last one moved is known.</summary>
    internal static void Step()
    {
        (moved, coming) = (coming, moved);
        coming.Clear();
    }

    /// <summary>All that moved is laid where it is in this frame. What was put elsewhere since, or hangs under another now, stays there.</summary>
    internal static void Lay()
    {
        // (While the game's time stands still, so does everything where it was drawn last.)
        if (!Time.StandsStill) share = (float)Engine.GetPhysicsInterpolationFraction();
        for (int i = 0; i < moved.Count; i++)
        {
            var move = moved[i];
            move.IsLaid = move.Body && move.Body.Moves == move.Moves;
            if (move.IsLaid)
            {
                move.Body.GetLocalPositionAndRotation(out move.At, out move.Turned);
                move.Body.Follow(Vector3.Lerp(move.WasAt, move.At, share), Quaternion.Slerp(move.WasTurned, move.Turned, share), true);
                move.Moves = move.Body.Moves;
            }

            moved[i] = move;
        }
    }

    /// <summary>The frame is drawn: all is where the physics has it again, but for what was moved meanwhile.</summary>
    internal static void Back()
    {
        for (int i = 0; i < moved.Count; i++)
        {
            var move = moved[i];
            if (!move.IsLaid || !move.Body || move.Body.Moves != move.Moves) continue;
            move.Body.Follow(move.At, move.Turned, true);
            move.Moves = move.Body.Moves;
            moved[i] = move;
        }
    }

    internal static void Forget()
    {
        moved.Clear();
        coming.Clear();
    }

    /// <summary>What a step did to a body, seen from what it hangs under.</summary>
    internal struct Move
    {
        internal Transform Body;
        internal Vector3 WasAt, At;
        internal Quaternion WasTurned, Turned;
        internal int Moves;         // how often it had moved by then: another number means that someone else put it elsewhere
        internal bool IsLaid;
    }
}
