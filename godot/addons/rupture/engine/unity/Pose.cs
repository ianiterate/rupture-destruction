namespace UnityEngine;

public struct Pose
{
    public Vector3 position;
    public Quaternion rotation;
    public Pose(Vector3 position, Quaternion rotation) { this.position = position; this.rotation = rotation; }
}
