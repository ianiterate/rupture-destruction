namespace UnityEngine;

public struct Plane
{
    public Vector3 normal;
    public float distance;
    public Plane(Vector3 normal, Vector3 at) { this.normal = normal.normalized; distance = -Vector3.Dot(this.normal, at); }
    public Plane(Vector3 normal, float distance) { this.normal = normal.normalized; this.distance = distance; }
    public Plane(Vector3 a, Vector3 b, Vector3 c) : this(Vector3.Cross(b - a, c - a), a) { }
    public bool GetSide(Vector3 p) => GetDistanceToPoint(p) > 0f;
    public void Flip() { normal = -normal; distance = -distance; }
    public Vector3 ClosestPointOnPlane(Vector3 p) => p - normal * GetDistanceToPoint(p);
    public float GetDistanceToPoint(Vector3 p) => Vector3.Dot(normal, p) + distance;
}
