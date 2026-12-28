using System;

namespace UnityEngine;

public struct Matrix4x4 : IEquatable<Matrix4x4>
{
    const float Square = 1e-3f;     // two axes whose product is less are square to each other

    public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
    public Matrix4x4(Vector4 a, Vector4 b, Vector4 c, Vector4 d)
    {
        m00 = a.x; m10 = a.y; m20 = a.z; m30 = a.w;
        m01 = b.x; m11 = b.y; m21 = b.z; m31 = b.w;
        m02 = c.x; m12 = c.y; m22 = c.z; m32 = c.w;
        m03 = d.x; m13 = d.y; m23 = d.z; m33 = d.w;
    }
    public static Matrix4x4 zero => default;
    public static Matrix4x4 identity { get { Matrix4x4 m = default; m.m00 = m.m11 = m.m22 = m.m33 = 1f; return m; } }
    public bool isIdentity => Equals(identity);
    /// <summary>Its numbers one after another, column by column.</summary>
    public float this[int i] => GetColumn(i >> 2) is var c ? (i & 3) switch { 0 => c.x, 1 => c.y, 2 => c.z, _ => c.w } : 0f;
    public Vector4 GetColumn(int i) => i switch { 0 => new(m00, m10, m20, m30), 1 => new(m01, m11, m21, m31), 2 => new(m02, m12, m22, m32), _ => new(m03, m13, m23, m33) };
    public void SetColumn(int i, Vector4 to)
    {
        if (i == 0) { m00 = to.x; m10 = to.y; m20 = to.z; m30 = to.w; }
        else if (i == 1) { m01 = to.x; m11 = to.y; m21 = to.z; m31 = to.w; }
        else if (i == 2) { m02 = to.x; m12 = to.y; m22 = to.z; m32 = to.w; }
        else { m03 = to.x; m13 = to.y; m23 = to.z; m33 = to.w; }
    }
    public Matrix4x4 transpose => new() { m00 = m00, m01 = m10, m02 = m20, m03 = m30, m10 = m01, m11 = m11, m12 = m21, m13 = m31, m20 = m02, m21 = m12, m22 = m22, m23 = m32, m30 = m03, m31 = m13, m32 = m23, m33 = m33 };
    public Vector3 GetPosition() => new(m03, m13, m23);
    public Vector3 MultiplyPoint3x4(Vector3 p) => new(m00 * p.x + m01 * p.y + m02 * p.z + m03, m10 * p.x + m11 * p.y + m12 * p.z + m13, m20 * p.x + m21 * p.y + m22 * p.z + m23);
    public Vector3 MultiplyPoint(Vector3 p) => MultiplyPoint3x4(p);
    public Vector3 MultiplyVector(Vector3 p) => new(m00 * p.x + m01 * p.y + m02 * p.z, m10 * p.x + m11 * p.y + m12 * p.z, m20 * p.x + m21 * p.y + m22 * p.z);
    public float determinant => m00 * (m11 * m22 - m12 * m21) - m01 * (m10 * m22 - m12 * m20) + m02 * (m10 * m21 - m11 * m20);
    public Vector3 lossyScale => new(MathF.Sqrt(m00 * m00 + m10 * m10 + m20 * m20) * (determinant < 0f ? -1f : 1f), MathF.Sqrt(m01 * m01 + m11 * m11 + m21 * m21), MathF.Sqrt(m02 * m02 + m12 * m12 + m22 * m22));
    public Quaternion rotation { get { var s = lossyScale; return Quaternion.FromAxes((Vector3)GetColumn(0) / s.x, (Vector3)GetColumn(1) / s.y, (Vector3)GetColumn(2) / s.z); } }
    public bool ValidTRS()
    {
        Vector3 a = GetColumn(0), b = GetColumn(1), c = GetColumn(2);
        return Mathf.Abs(Vector3.Dot(a.normalized, b.normalized)) < Square && Mathf.Abs(Vector3.Dot(a.normalized, c.normalized)) < Square && Mathf.Abs(Vector3.Dot(b.normalized, c.normalized)) < Square && Mathf.Abs(determinant) > 1e-12f;
    }
    internal static Matrix4x4 From(Godot.Transform3D t) => new()
    {
        m00 = t.Basis.X.X, m10 = t.Basis.X.Y, m20 = t.Basis.X.Z, m01 = t.Basis.Y.X, m11 = t.Basis.Y.Y, m21 = t.Basis.Y.Z,
        m02 = t.Basis.Z.X, m12 = t.Basis.Z.Y, m22 = t.Basis.Z.Z, m03 = t.Origin.X, m13 = t.Origin.Y, m23 = t.Origin.Z, m33 = 1f,
    };
    public static Matrix4x4 Translate(Vector3 v) { var m = identity; m.m03 = v.x; m.m13 = v.y; m.m23 = v.z; return m; }
    public static Matrix4x4 Scale(Vector3 v) { var m = identity; m.m00 = v.x; m.m11 = v.y; m.m22 = v.z; return m; }
    public static Matrix4x4 Rotate(Quaternion q) => TRS(Vector3.zero, q, Vector3.one);
    public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s)
    {
        Vector3 x = q * Vector3.right * s.x, y = q * Vector3.up * s.y, z = q * Vector3.forward * s.z;
        return new Matrix4x4 { m00 = x.x, m10 = x.y, m20 = x.z, m01 = y.x, m11 = y.y, m21 = y.z, m02 = z.x, m12 = z.y, m22 = z.z, m03 = p.x, m13 = p.y, m23 = p.z, m33 = 1f };
    }
    public Matrix4x4 inverse
    {
        get
        {
            float d = 1f / determinant;
            Matrix4x4 r = default;
            r.m00 = (m11 * m22 - m12 * m21) * d; r.m01 = (m02 * m21 - m01 * m22) * d; r.m02 = (m01 * m12 - m02 * m11) * d;
            r.m10 = (m12 * m20 - m10 * m22) * d; r.m11 = (m00 * m22 - m02 * m20) * d; r.m12 = (m02 * m10 - m00 * m12) * d;
            r.m20 = (m10 * m21 - m11 * m20) * d; r.m21 = (m01 * m20 - m00 * m21) * d; r.m22 = (m00 * m11 - m01 * m10) * d;
            r.m33 = 1f;
            var t = r.MultiplyVector(GetPosition());
            r.m03 = -t.x; r.m13 = -t.y; r.m23 = -t.z;
            return r;
        }
    }
    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
    {
        Matrix4x4 r = default;
        r.m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20; r.m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21;
        r.m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22; r.m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03;
        r.m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20; r.m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21;
        r.m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22; r.m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13;
        r.m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20; r.m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21;
        r.m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22; r.m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23;
        r.m33 = 1f;
        return r;
    }
    public bool Equals(Matrix4x4 other) => m00 == other.m00 && m10 == other.m10 && m20 == other.m20 && m01 == other.m01 && m11 == other.m11 && m21 == other.m21 && m02 == other.m02 && m12 == other.m12 && m22 == other.m22 && m03 == other.m03 && m13 == other.m13 && m23 == other.m23;
    public override bool Equals(object obj) => obj is Matrix4x4 m && Equals(m);
    public static bool operator ==(Matrix4x4 a, Matrix4x4 b) => a.Equals(b);
    public static bool operator !=(Matrix4x4 a, Matrix4x4 b) => !a.Equals(b);
    public override int GetHashCode() => HashCode.Combine(m00, m11, m22, m03, m13, m23);
    public string ToString(string format, IFormatProvider by) => string.Join(' ', Array.ConvertAll(new[] { m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23 }, one => one.ToString(format, by)));
    internal Godot.Transform3D G => new(new Godot.Basis(new Godot.Vector3(m00, m10, m20), new Godot.Vector3(m01, m11, m21), new Godot.Vector3(m02, m12, m22)), new Godot.Vector3(m03, m13, m23));
}
