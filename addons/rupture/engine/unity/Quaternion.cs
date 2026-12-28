using System;

namespace UnityEngine;

public struct Quaternion
{
    const float Same = 0.999999f;       // two turns, or two ways, whose product is more are one
    public float x, y, z, w;
    public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    public static Quaternion identity => new(0f, 0f, 0f, 1f);
    internal Godot.Quaternion G => new(x, y, z, w);
    internal static Quaternion From(Godot.Quaternion q) => new(q.X, q.Y, q.Z, q.W);
    public Quaternion normalized { get { float m = MathF.Sqrt(x * x + y * y + z * z + w * w); return m < 1e-12f ? identity : new(x / m, y / m, z / m, w / m); } }
    public static Quaternion Inverse(Quaternion q) => new(-q.x, -q.y, -q.z, q.w);
    public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
    public static float Angle(Quaternion a, Quaternion b) { float d = Mathf.Min(Mathf.Abs(Dot(a, b)), 1f); return d > Same ? 0f : MathF.Acos(d) * 2f * Mathf.Rad2Deg; }
    public static Quaternion AngleAxis(float degrees, Vector3 axis)
    {
        axis = axis.normalized;
        float h = degrees * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h);
        return axis == Vector3.zero ? identity : new(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h));
    }
    public void ToAngleAxis(out float degrees, out Vector3 axis)
    {
        float s = MathF.Sqrt(Mathf.Max(0f, 1f - w * w));
        degrees = 2f * MathF.Acos(Mathf.Clamp(w, -1f, 1f)) * Mathf.Rad2Deg;
        axis = s < 1e-4f ? Vector3.right : new Vector3(x / s, y / s, z / s);
    }
    public static Quaternion FromToRotation(Vector3 a, Vector3 b)
    {
        a = a.normalized; b = b.normalized;
        float d = Vector3.Dot(a, b);
        if (d < -Same) return AngleAxis(180f, Vector3.Cross(a, MathF.Abs(a.x) < 0.9f ? Vector3.right : Vector3.up));
        var c = Vector3.Cross(a, b);
        return new Quaternion(c.x, c.y, c.z, 1f + d).normalized;
    }
    public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
    public static Quaternion LookRotation(Vector3 f, Vector3 up)
    {
        f = f.normalized;
        if (f == Vector3.zero) return identity;
        var r = Vector3.Cross(up, f).normalized;
        if (r == Vector3.zero) return FromToRotation(Vector3.forward, f);
        var u = Vector3.Cross(f, r);
        return FromAxes(r, u, f);
    }
    internal static Quaternion FromAxes(Vector3 r, Vector3 u, Vector3 f)
    {
        var b = new Godot.Basis(r.G, u.G, f.G);
        return From(b.Orthonormalized().GetRotationQuaternion());
    }
    public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => From(a.G.Slerp(b.G, Mathf.Clamp01(t)));
    public static Quaternion operator *(Quaternion a, Quaternion b) => new(
        a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
        a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
    public static Vector3 operator *(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.x, q.y, q.z);
        var t = Vector3.Cross(u, v) * 2f;
        return v + t * q.w + Vector3.Cross(u, t);
    }
    public static bool operator ==(Quaternion a, Quaternion b) => Dot(a, b) > Same;
    public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);
    public override bool Equals(object obj) => obj is Quaternion q && q.x == x && q.y == y && q.z == z && q.w == w;
    public override int GetHashCode() => HashCode.Combine(x, y, z, w);
}
