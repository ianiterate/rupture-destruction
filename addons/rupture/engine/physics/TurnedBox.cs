using System;

namespace UnityEngine;

/// <summary>A box that is turned any way, and how far another one is into it.</summary>
readonly struct TurnedBox
{
    readonly Vector3 middle, half, right, up, forward;

    TurnedBox(Vector3 middle, Vector3 half, Quaternion turn)
    {
        this.middle = middle;
        this.half = half;
        right = turn * Vector3.right;
        up = turn * Vector3.up;
        forward = turn * Vector3.forward;
    }

    /// <summary>The box round a collider, if it were at a place and turned so.</summary>
    internal static TurnedBox Of(Collider one, Vector3 place, Quaternion turn)
    {
        var box = one.Own;
        var scale = one.transform.lossyScale;
        return new TurnedBox(place + turn * Vector3.Scale(box.center, scale), Vector3.Scale(box.extents, scale), turn);
    }

    /// <summary>Whether they overlap, and the shortest way this one has to go to be out of the other.</summary>
    internal bool Into(in TurnedBox other, out Vector3 way, out float depth)
    {
        way = Vector3.up;
        depth = float.MaxValue;
        // (Two boxes are apart if they are along one of these: the sides of both, and what stands across a side of each.)
        ReadOnlySpan<Vector3> axes = stackalloc Vector3[]
        {
            right, up, forward, other.right, other.up, other.forward,
            Vector3.Cross(right, other.right), Vector3.Cross(right, other.up), Vector3.Cross(right, other.forward),
            Vector3.Cross(up, other.right), Vector3.Cross(up, other.up), Vector3.Cross(up, other.forward),
            Vector3.Cross(forward, other.right), Vector3.Cross(forward, other.up), Vector3.Cross(forward, other.forward),
        };
        var between = middle - other.middle;
        foreach (var axis in axes)
        {
            float length = axis.magnitude;
            if (length < 1e-4f) continue;       // (two sides that run the same way)
            var along = axis / length;
            float apart = Vector3.Dot(between, along), into = Reach(along) + other.Reach(along) - Mathf.Abs(apart);
            if (into <= 0f) { depth = 0f; return false; }
            if (into >= depth) continue;
            depth = into;
            way = apart < 0f ? -along : along;
        }

        return true;
    }

    // How far it reaches from its middle along a direction.
    float Reach(Vector3 along)
        => Mathf.Abs(Vector3.Dot(right, along)) * half.x + Mathf.Abs(Vector3.Dot(up, along)) * half.y + Mathf.Abs(Vector3.Dot(forward, along)) * half.z;
}
