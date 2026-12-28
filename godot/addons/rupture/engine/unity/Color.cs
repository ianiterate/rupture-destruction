using System;

namespace UnityEngine;

public struct Color : IEquatable<Color>
{
    public float r, g, b, a;
    public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
    internal readonly Godot.Color G => new(r, g, b, a);
    public static Color clear => default;
    public static Color operator +(Color a, Color b) => new(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
    public static Color operator /(Color a, float k) => a * (1f / k);
    public static bool operator ==(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 1e-5f;
    public static bool operator !=(Color a, Color b) => !(a == b);
    public readonly bool Equals(Color other) => r == other.r && g == other.g && b == other.b && a == other.a;
    public override readonly bool Equals(object obj) => obj is Color c && Equals(c);
    public override readonly int GetHashCode() => HashCode.Combine(r, g, b, a);
    public static Color white => new(1, 1, 1);
    public static Color black => new(0, 0, 0);
    public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
    public static Color operator *(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a * k);
}
