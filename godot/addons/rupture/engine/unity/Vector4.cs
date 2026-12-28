using System;

namespace UnityEngine;

public struct Vector4
{
    public float x, y, z, w;
    public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    public float magnitude => MathF.Sqrt(x * x + y * y + z * z + w * w);
    public static Vector4 zero => default;
    public static Vector4 operator +(Vector4 a, Vector4 b) => new(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
    public static Vector4 operator *(Vector4 a, float k) => new(a.x * k, a.y * k, a.z * k, a.w * k);
    public static Vector4 operator /(Vector4 a, float k) => a * (1f / k);
    public static implicit operator Vector3(Vector4 v) => new(v.x, v.y, v.z);
    public static implicit operator Vector4(Vector3 v) => new(v.x, v.y, v.z, 0f);
}
