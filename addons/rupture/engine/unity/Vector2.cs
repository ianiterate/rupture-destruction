using System;

namespace UnityEngine;

public struct Vector2 : IEquatable<Vector2>
{
    public float x, y;
    public Vector2(float x, float y) { this.x = x; this.y = y; }
    public static Vector2 zero => default;
    public static Vector2 one => new(1f, 1f);
    public float sqrMagnitude => x * x + y * y;
    public float magnitude => MathF.Sqrt(sqrMagnitude);
    public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
    public float this[int i] { get => i == 0 ? x : y; set { if (i == 0) x = value; else y = value; } }
    public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
    public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
    public static Vector2 Min(Vector2 a, Vector2 b) => new(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
    public static Vector2 Max(Vector2 a, Vector2 b) => new(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    public static Vector2 Scale(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
    public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
    public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y);
    public static Vector2 operator *(Vector2 a, float k) => new(a.x * k, a.y * k);
    public static Vector2 operator *(float k, Vector2 a) => new(a.x * k, a.y * k);
    public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);
    public static Vector2 operator /(Vector2 a, float k) => new(a.x / k, a.y / k);
    public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < Vector3.Same;
    public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
    public static implicit operator Vector2(Vector3 v) => new(v.x, v.y);
    public static implicit operator Vector3(Vector2 v) => new(v.x, v.y, 0f);
    public bool Equals(Vector2 other) => x == other.x && y == other.y;
    public override bool Equals(object obj) => obj is Vector2 v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(x, y);
}
