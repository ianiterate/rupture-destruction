using System;

namespace UnityEngine;

public struct Bounds : IEquatable<Bounds>
{
    Vector3 c, e;
    public Bounds(Vector3 centre, Vector3 size) { c = centre; e = size * 0.5f; }
    public Vector3 center { get => c; set => c = value; }
    public Vector3 extents { get => e; set => e = value; }
    public Vector3 size { get => e * 2f; set => e = value * 0.5f; }
    public Vector3 min { get => c - e; set => SetMinMax(value, max); }
    public Vector3 max { get => c + e; set => SetMinMax(min, value); }
    public void SetMinMax(Vector3 a, Vector3 b) { e = (b - a) * 0.5f; c = a + e; }
    public void Encapsulate(Vector3 p) => SetMinMax(Vector3.Min(min, p), Vector3.Max(max, p));
    public void Encapsulate(Bounds b) => SetMinMax(Vector3.Min(min, b.min), Vector3.Max(max, b.max));
    public void Expand(float by) => e += Vector3.one * (by * 0.5f);
    public void Expand(Vector3 by) => e += by * 0.5f;
    public bool Contains(Vector3 p) => SqrDistance(p) <= 0f;
    public Vector3 ClosestPoint(Vector3 p) => Vector3.Min(max, Vector3.Max(min, p));
    public float SqrDistance(Vector3 p) => (ClosestPoint(p) - p).sqrMagnitude;
    public bool Intersects(Bounds b) => Mathf.Abs(c.x - b.c.x) <= e.x + b.e.x && Mathf.Abs(c.y - b.c.y) <= e.y + b.e.y && Mathf.Abs(c.z - b.c.z) <= e.z + b.e.z;
    public bool IntersectRay(Ray r) => IntersectRay(r, out _);
    public bool IntersectRay(Ray r, out float distance)
    {
        float near = float.NegativeInfinity, far = float.PositiveInfinity;
        distance = 0f;
        for (int i = 0; i < 3; i++)
        {
            float o = r.origin[i] - c[i], d = r.direction[i];
            if (Mathf.Abs(d) < 1e-9f) { if (Mathf.Abs(o) > e[i]) return false; continue; }
            float a = (-e[i] - o) / d, b = (e[i] - o) / d;
            near = Mathf.Max(near, Mathf.Min(a, b)); far = Mathf.Min(far, Mathf.Max(a, b));
        }
        distance = near;
        return near <= far && far >= 0f;
    }
    public string ToString(string format, IFormatProvider by) => $"Center: {c.ToString(format, by)}, Extents: {e.ToString(format, by)}";
    public bool Equals(Bounds other) => c.Equals(other.c) && e.Equals(other.e);
    public override bool Equals(object obj) => obj is Bounds b && Equals(b);
    public static bool operator ==(Bounds a, Bounds b) => a.c == b.c && a.e == b.e;
    public static bool operator !=(Bounds a, Bounds b) => !(a == b);
    public override int GetHashCode() => HashCode.Combine(c, e);
}
