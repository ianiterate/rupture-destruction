using System;

namespace UnityEngine;

// (Unity counts its axes the left-handed way and Godot the right-handed way. The numbers are handed over as they are, so what is
// computed here is seen in Godot as in a mirror. Nothing in Rupture minds: only a triangle's corners go round the other way,
// and MeshMaker, MeshReader and MeshCollider turn them.)
public struct Vector3 : IEquatable<Vector3>
{
    internal const float Same = 9.99999944E-11f;    // two points nearer than this are one, m2: as Unity has it
    const float Nothing = 1e-15f;                   // shorter than this it has no way of its own, m2

    public float x, y, z;
    public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    public Vector3(float x, float y) { this.x = x; this.y = y; z = 0f; }
    public static Vector3 zero => default;
    public static Vector3 one => new(1f, 1f, 1f);
    public static Vector3 up => new(0f, 1f, 0f);
    public static Vector3 down => new(0f, -1f, 0f);
    public static Vector3 right => new(1f, 0f, 0f);
    public static Vector3 left => new(-1f, 0f, 0f);
    public static Vector3 forward => new(0f, 0f, 1f);
    public static Vector3 back => new(0f, 0f, -1f);
    public static Vector3 positiveInfinity => new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
    public static Vector3 negativeInfinity => new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
    public float sqrMagnitude => x * x + y * y + z * z;
    public float magnitude => MathF.Sqrt(sqrMagnitude);
    public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
    public void Normalize() => this = normalized;
    public float this[int i]
    {
        get => i switch { 0 => x, 1 => y, _ => z };
        set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; }
    }
    public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    public static Vector3 Scale(Vector3 a, Vector3 b) => new(a.x * b.x, a.y * b.y, a.z * b.z);
    public static Vector3 Min(Vector3 a, Vector3 b) => new(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
    public static Vector3 Max(Vector3 a, Vector3 b) => new(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
    public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
    public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { float la = a.magnitude, lb = b.magnitude; return Lerp(a, b, t).normalized * Mathf.Lerp(la, lb, t); }
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    public static Vector3 ClampMagnitude(Vector3 v, float most) { float s = v.sqrMagnitude; return s > most * most ? v / MathF.Sqrt(s) * most : v; }
    public static float Angle(Vector3 a, Vector3 b)
    {
        float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
        return d < Nothing ? 0f : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg;
    }
    public static Vector3 Project(Vector3 v, Vector3 on) { float s = on.sqrMagnitude; return s < Nothing ? zero : on * (Dot(v, on) / s); }
    public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - Project(v, n);
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
    public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
    public static Vector3 operator *(float k, Vector3 a) => new(a.x * k, a.y * k, a.z * k);
    public static Vector3 operator /(Vector3 a, float k) => new(a.x / k, a.y / k, a.z / k);
    public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < Same;
    public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
    public bool Equals(Vector3 other) => x == other.x && y == other.y && z == other.z;
    public override bool Equals(object obj) => obj is Vector3 v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(x, y, z);
    public override string ToString() => $"({x:F2}, {y:F2}, {z:F2})";
    public string ToString(string format, IFormatProvider by) => $"({x.ToString(format, by)}, {y.ToString(format, by)}, {z.ToString(format, by)})";
    internal Godot.Vector3 G => new(x, y, z);
    internal static Vector3 From(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
