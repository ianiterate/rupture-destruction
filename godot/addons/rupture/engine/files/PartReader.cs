using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Rupture;

/// <summary>Reads what files of ours are made of: what <see cref="PartWriter"/> wrote.</summary>
class PartReader
{
    const int AtOnce = 1 << 16;      // bytes: number by number it takes three times as long

    readonly BinaryReader r;

    protected PartReader(BinaryReader r) => this.r = r;

    protected static BinaryReader Unpack(byte[] packed) => new(new BufferedStream(new BrotliStream(new MemoryStream(packed), CompressionMode.Decompress), AtOnce));

    protected float F() => r.ReadSingle();
    protected int I() => r.ReadInt32();
    protected string Text() => r.ReadString();
    protected bool Yes() => r.ReadBoolean();
    float Part() => r.ReadByte() / 255f;
    protected Vector3 V() => new(F(), F(), F());

    protected Bounds Box()
    {
        var middle = V();
        return new Bounds(middle, V());
    }

    protected T[] Many<T>(Func<T> one)
    {
        var all = new T[I()];
        for (int i = 0; i < all.Length; i++) all[i] = one();
        return all;
    }

    protected Mesh Mesh()
    {
        int kind = I();     // 0: there is none; 2: its points have colours; 3: in four bytes each, as they are written now
        if (kind == 0) return null;
        int n = I();
        var p = new Vector3[n]; var s = new Vector3[n]; var u = new Vector2[n];
        for (int i = 0; i < n; i++) { p[i] = V(); s[i] = V(); u[i] = new Vector2(F(), F()); }
        var tints = kind > 1 ? new Color[n] : Array.Empty<Color>();
        for (int i = 0; i < tints.Length; i++) tints[i] = kind == 3 ? new Color(Part(), Part(), Part(), Part()) : new Color(F(), F(), F(), F());
        var m = new Mesh { vertices = p, normals = s, uv = u, colors = tints, bounds = Box() };
        for (int sub = 0, all = I(); sub < all; sub++) m.SetTriangles(Many(I), sub);
        return m;
    }
}
