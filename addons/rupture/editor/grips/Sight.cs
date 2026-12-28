#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>The line from the eye through the mouse, in the space of what is dragged.</summary>
/// <param name="From">The eye.</param>
/// <param name="Way">Which way it looks through the mouse, of length 1.</param>
/// <param name="Ahead">Which way the camera itself looks, of length 1.</param>
readonly record struct Sight(Vector3 From, Vector3 Way, Vector3 Ahead)
{
    /// <summary>The line through a point of the 3D view.</summary>
    /// <param name="camera">Its camera.</param>
    /// <param name="mouse">The point, in pixels.</param>
    /// <param name="space">The space it is asked in, in the world.</param>
    internal static Sight Of(Camera3D camera, Vector2 mouse, Transform3D space)
    {
        var there = space.AffineInverse();
        var from = there * camera.ProjectRayOrigin(mouse);
        return new Sight(from, (there * (camera.ProjectRayOrigin(mouse) + camera.ProjectRayNormal(mouse)) - from).Normalized(), (there.Basis * -camera.GlobalBasis.Z).Normalized());
    }

    /// <summary>The same line in another space.</summary>
    /// <param name="to">That space, seen from the one it is in.</param>
    internal Sight In(Transform3D to)
    {
        var there = to.AffineInverse();
        return new Sight(there * From, (there.Basis * Way).Normalized(), (there.Basis * Ahead).Normalized());
    }

    /// <summary>Where it meets a plane; a point on the plane if it never does.</summary>
    /// <param name="on">A point of the plane.</param>
    /// <param name="across">Square to it.</param>
    internal Vector3 Meets(Vector3 on, Vector3 across)
    {
        float slant = Way.Dot(across);
        return Mathf.Abs(slant) < 1e-4f ? on : From + Way * ((on - From).Dot(across) / slant);
    }

    /// <summary>How far along an axis it comes nearest to that.</summary>
    /// <param name="start">Where the axis starts.</param>
    /// <param name="axis">Which way it goes, of length 1.</param>
    internal float Along(Vector3 start, Vector3 axis)
    {
        float slant = Way.Dot(axis), apart = 1f - slant * slant;
        if (apart < 1e-4f) return 0f;       // (seen end on: it says nothing)
        var between = start - From;
        return (slant * between.Dot(Way) - between.Dot(axis)) / apart;
    }
}
#endif
