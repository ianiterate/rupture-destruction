using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>The way the camera flies from one chapter to the next.</summary>
static class Route
{
    const float Round = 10f;        // m before and after a corner in which it turns
    const int Samples = 16;

    // Through the door, and on the range along its wall: the stands are in the straight way.
    static readonly Vector3 door = new(Hall.East, Hall.DoorHigh * 0.55f, 0f), before = new(Hall.East + 2.5f, 4.5f, 17f);

    /// <summary>Where it is on its way.</summary>
    /// <param name="a">Where it left.</param>
    /// <param name="b">Where it goes.</param>
    /// <param name="share">How much of the way it has gone.</param>
    internal static Transform3D Between(Transform3D a, Transform3D b, float share)
    {
        var turn = new Basis(a.Basis.GetRotationQuaternion().Slerp(b.Basis.GetRotationQuaternion(), share));
        bool leaves = a.Origin.X > Hall.East, enters = b.Origin.X > Hall.East;
        if (leaves != enters) return new Transform3D(turn, Along(leaves ? [a.Origin, before, door, b.Origin] : [a.Origin, door, before, b.Origin], share));
        // (It rises over what stands between.)
        float over = Mathf.Min(5f, a.Origin.DistanceTo(b.Origin) * 0.12f) * Mathf.Sin(share * Mathf.Pi);
        return new Transform3D(turn, a.Origin.Lerp(b.Origin, share) + Vector3.Up * over);
    }

    // From corner to corner, each of them rounded: the mean of the way a little back and a little on.
    static Vector3 Along(ReadOnlySpan<Vector3> corners, float share)
    {
        float length = 0f;
        for (int i = 1; i < corners.Length; i++) length += corners[i - 1].DistanceTo(corners[i]);
        float at = share * length, reach = Mathf.Min(Round, Mathf.Min(at, length - at));
        var sum = Vector3.Zero;
        for (int i = 0; i < Samples; i++) sum += Straight(corners, at + reach * ((i + 0.5f) * 2f / Samples - 1f));
        return sum / Samples;
    }

    static Vector3 Straight(ReadOnlySpan<Vector3> corners, float at)
    {
        for (int i = 1; i < corners.Length; i++)
        {
            float leg = corners[i - 1].DistanceTo(corners[i]);
            if (at <= leg) return corners[i - 1].Lerp(corners[i], at / Mathf.Max(leg, 1e-4f));
            at -= leg;
        }

        return corners[^1];
    }
}
