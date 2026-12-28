using Godot;

namespace Rupture.Showcase;

/// <summary>What the mouse points at.</summary>
/// <param name="From">Where the camera is.</param>
/// <param name="Way">The way from it through the mouse.</param>
/// <param name="Point">What it meets, or a point far off.</param>
/// <param name="Side">The way the surface there faces.</param>
/// <param name="Body">The body it is.</param>
/// <param name="Met">Whether it meets anything.</param>
readonly record struct Aim(Vector3 From, Vector3 Way, Vector3 Point, Vector3 Side, Rid Body, bool Met)
{
    const float Far = 60f;

    /// <summary>Reads it.</summary>
    /// <param name="eye">The camera.</param>
    /// <param name="mouse">Where the mouse is on screen.</param>
    internal static Aim Of(Camera3D eye, Vector2 mouse) => Along(eye.GetWorld3D(), eye.ProjectRayOrigin(mouse), eye.ProjectRayNormal(mouse));

    /// <summary>The same from the camera to a point, for a film.</summary>
    internal static Aim At(Camera3D eye, Vector3 point) => Along(eye.GetWorld3D(), eye.GlobalPosition, (point - eye.GlobalPosition).Normalized());

    /// <summary>The same for the middle of the view.</summary>
    internal static Aim Ahead(Camera3D eye) => Along(eye.GetWorld3D(), eye.GlobalPosition, -eye.GlobalBasis.Z);

    static Aim Along(World3D world, Vector3 from, Vector3 way)
    {
        // (Every layer: thin loose pieces and dents are on layers of Rupture's own.)
        using var ask = PhysicsRayQueryParameters3D.Create(from, from + way * 150f, uint.MaxValue);
        using var hit = world.DirectSpaceState.IntersectRay(ask);
        return hit.Count > 0 ? new Aim(from, way, hit["position"].AsVector3(), hit["normal"].AsVector3(), hit["rid"].AsRid(), true) : new Aim(from, way, from + way * Far, -way, default, false);
    }

    /// <summary>To the right, along the floor.</summary>
    internal Vector3 Right => Way.Cross(Vector3.Up).Normalized();

    /// <summary>The way it looks, along the floor.</summary>
    internal Vector3 Flat => (Way with { Y = 0f }).Normalized() is { } flat && flat != Vector3.Zero ? flat : Vector3.Forward;
}
