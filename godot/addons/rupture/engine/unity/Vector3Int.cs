using System;

namespace UnityEngine;

public struct Vector3Int : IEquatable<Vector3Int>
{
    public int x, y, z;
    public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
    public static Vector3Int zero => default;
    public static Vector3Int one => new(1, 1, 1);
    public int this[int i] { readonly get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
    public readonly int sqrMagnitude => x * x + y * y + z * z;
    public static Vector3Int Max(Vector3Int a, Vector3Int b) => new(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
    public static Vector3Int CeilToInt(Vector3 v) => new(Mathf.CeilToInt(v.x), Mathf.CeilToInt(v.y), Mathf.CeilToInt(v.z));
    public static Vector3Int RoundToInt(Vector3 v) => new(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y), Mathf.RoundToInt(v.z));
    public static Vector3Int FloorToInt(Vector3 v) => new(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z));
    public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3Int operator -(Vector3Int a, Vector3Int b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vector3Int operator *(Vector3Int a, int k) => new(a.x * k, a.y * k, a.z * k);
    public static Vector3Int operator *(int k, Vector3Int a) => a * k;
    public static bool operator ==(Vector3Int a, Vector3Int b) => a.x == b.x && a.y == b.y && a.z == b.z;
    public static bool operator !=(Vector3Int a, Vector3Int b) => !(a == b);
    public static implicit operator Vector3(Vector3Int v) => new(v.x, v.y, v.z);
    public readonly bool Equals(Vector3Int other) => this == other;
    public override readonly bool Equals(object obj) => obj is Vector3Int v && Equals(v);
    public override readonly int GetHashCode() => HashCode.Combine(x, y, z);
    public override readonly string ToString() => $"({x}, {y}, {z})";
}
