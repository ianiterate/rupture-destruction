using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Rupture;

/// <summary>Writes what files of ours are made of, in the order <see cref="PartReader"/> reads it.</summary>
class PartWriter
{
    protected PartWriter(BinaryWriter w) => W = w;

    protected BinaryWriter W { get; }

    /// <summary>Has something written, and packs it.</summary>
    // (All in one go: number by number the packing makes it larger instead of six times smaller.)
    protected static byte[] Pack(Action<BinaryWriter> write)
    {
        using var plain = new MemoryStream();
        using var into = new MemoryStream();
        using (var w = new BinaryWriter(plain, Encoding.UTF8, true)) write(w);
        using (var packing = new BrotliStream(into, CompressionLevel.Optimal, true)) packing.Write(plain.GetBuffer(), 0, (int)plain.Length);
        return into.ToArray();
    }

    protected void Many<T>(T[] all, Action<T> one) { W.Write(all.Length); foreach (var x in all) one(x); }
    protected void V(Vector3 v) { W.Write(v.x); W.Write(v.y); W.Write(v.z); }
    protected void Box(Bounds b) { V(b.center); V(b.size); }

    protected void Mesh(Mesh m)
    {
        var tints = m ? m.colors : Array.Empty<Color>();
        bool inBytes = !Array.Exists(tints, VertexColours.TooBright);
        W.Write(!m ? 0 : tints.Length == 0 ? 1 : inBytes ? 3 : 2);
        if (!m) return;
        var p = m.vertices; var n = m.normals; var u = m.uv;
        W.Write(p.Length);
        for (int i = 0; i < p.Length; i++)
        {
            V(p[i]); V(i < n.Length ? n[i] : Vector3.up);
            W.Write(i < u.Length ? u[i].x : 0f); W.Write(i < u.Length ? u[i].y : 0f);
        }
        foreach (var t in tints)
        {
            var four = VertexColours.InBytes(t);
            if (inBytes) { W.Write(four.r); W.Write(four.g); W.Write(four.b); W.Write(four.a); }
            else { W.Write(t.r); W.Write(t.g); W.Write(t.b); W.Write(t.a); }
        }

        Box(m.bounds);
        W.Write(m.subMeshCount);
        for (int sub = 0; sub < m.subMeshCount; sub++) Many(m.GetTriangles(sub), W.Write);
    }
}
