using Godot;

namespace Rupture.Showcase;

/// <summary>How a bay is looked at: the camera circles a point of it.</summary>
/// <param name="At">That point, in the bay.</param>
/// <param name="Yaw">The camera's angle round it, degrees: 0 from the aisle, positive from the right.</param>
/// <param name="Pitch">Its angle over it, degrees; below 0 it looks up.</param>
/// <param name="Distance">How far off it is, m.</param>
readonly record struct View(Vector3 At, float Yaw, float Pitch, float Distance)
{
    /// <summary>Where the camera is, in the bay.</summary>
    internal Vector3 Eye
    {
        get
        {
            var (sin, cos) = Mathf.SinCos(Mathf.DegToRad(Yaw));
            var (up, flat) = Mathf.SinCos(Mathf.DegToRad(Pitch));
            return At + new Vector3(sin * flat, up, cos * flat) * Distance;
        }
    }
}
