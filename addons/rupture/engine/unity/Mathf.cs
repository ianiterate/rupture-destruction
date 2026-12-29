using System;

namespace UnityEngine;

public static class Mathf
{
    public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = float.Epsilon, Infinity = float.PositiveInfinity;
    public static float Max(float a, float b) => a > b ? a : b;
    public static int Max(int a, int b) => a > b ? a : b;
    public static float Max(params float[] a) { float m = a[0]; foreach (float x in a) if (x > m) m = x; return m; }
    public static int Max(params int[] a) { int m = a[0]; foreach (int x in a) if (x > m) m = x; return m; }
    public static float Min(float a, float b) => a < b ? a : b;
    public static int Min(int a, int b) => a < b ? a : b;
    public static float Min(params float[] a) { float m = a[0]; foreach (float x in a) if (x < m) m = x; return m; }
    public static int Min(params int[] of) { int least = of[0]; foreach (int one in of) least = Math.Min(least, one); return least; }
    /// <summary>The least power of two that is not less.</summary>
    public static int NextPowerOfTwo(int of) => (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)of);
    public static float Abs(float a) => MathF.Abs(a);
    public static int Abs(int a) => Math.Abs(a);
    public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    public static float Clamp01(float v) => Clamp(v, 0f, 1f);
    public static float Sqrt(float v) => MathF.Sqrt(v);
    public static float Sin(float v) => MathF.Sin(v);
    public static float Cos(float v) => MathF.Cos(v);
    public static float Tan(float v) => MathF.Tan(v);
    public static float Acos(float v) => MathF.Acos(v);
    public static float Asin(float v) => MathF.Asin(v);
    public static float Atan2(float y, float x) => MathF.Atan2(y, x);
    public static float Pow(float a, float b) => MathF.Pow(a, b);
    public static float Exp(float a) => MathF.Exp(a);
    public static float Log(float a) => MathF.Log(a);
    public static float Log(float a, float p) => MathF.Log(a, p);
    public static float Sign(float a) => a >= 0f ? 1f : -1f;
    public static float Floor(float a) => MathF.Floor(a);
    public static float Ceil(float a) => MathF.Ceiling(a);
    public static float Round(float a) => MathF.Round(a);
    public static int FloorToInt(float a) => (int)MathF.Floor(a);
    public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
    public static int RoundToInt(float a) => (int)MathF.Round(a);
    public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
    public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
    public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
    public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
    public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
    /// <summary>Smooth noise over a plane, 0 to 1.</summary>
    public static float PerlinNoise(float x, float y)
    {
        int ix = FloorToInt(x), iy = FloorToInt(y);
        float fx = x - ix, fy = y - iy, u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
        float low = LerpUnclamped(Slope(ix, iy, fx, fy), Slope(ix + 1, iy, fx - 1f, fy), u), high = LerpUnclamped(Slope(ix, iy + 1, fx, fy - 1f), Slope(ix + 1, iy + 1, fx - 1f, fy - 1f), u);
        return Clamp01(LerpUnclamped(low, high, v) * 0.7f + 0.5f);

        static float Slope(int cx, int cy, float dx, float dy)
        {
            uint h = (uint)cx * 374761393u + (uint)cy * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            float turn = ((h ^ (h >> 16)) & 0xFFFF) * (2f * PI / 65536f);
            return MathF.Cos(turn) * dx + MathF.Sin(turn) * dy;
        }
    }
    public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), 1.121039E-44f * 8f);
}
