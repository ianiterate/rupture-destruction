using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;
using Unity.Collections;

namespace UnityEngine;

public sealed class Mesh : Object
{
    MeshValues<Vector3> points, sides;
    MeshValues<Vector4> ways;
    MeshValues<Vector2> uvs;
    readonly Vector4[][] more = new Vector4[8][];       // its further sets of texture coordinates, from 1 on
    bool often;                                         // its points move from frame to frame
    Task ahead;                                         // what draws it is being made on another thread
    MeshValues<Color> tints;
    MeshValues<int>[] subs = Array.Empty<MeshValues<int>>();
    readonly Dictionary<int, ArrayMesh> made = new();
    readonly HashSet<int> stale = new(), given = new();     // (given: those that are drawn with the tangents that were set)
    public Bounds bounds;
    public Rendering.IndexFormat indexFormat;
    /// <summary>Whether its points can be asked for: not those of a mesh that only stands for one of the game's.</summary>
    public bool isReadable { get; internal set; } = true;
    /// <summary>The cut whose pieces are drawn together, if this is one of them and as it was cut.</summary>
    internal Rupture.WeldedCut Welded { get; set; }
    /// <summary>Another number each time its points or triangles were changed.</summary>
    internal int Changes { get; private set; }
    public Vector3[] vertices { get => points.Exact; set => points.Set(value); }
    public Vector3[] normals { get => sides.Exact; set => sides.Set(value); }
    public Vector4[] tangents { get => ways.Exact; set => ways.Set(value); }
    public Vector2[] uv { get => uvs.Exact; set => uvs.Set(value); }
    public Color[] colors { get => tints.Exact; set => tints.Set(value); }
    public int[] triangles
    {
        get => subs.Length == 1 ? subs[0].Exact : subs.SelectMany(sub => sub.Exact).ToArray();
        set { ForgetSubs(); subMeshCount = 1; subs[0].Set(value); }
    }
    /// <summary>Which bones move each point.</summary>
    public BoneWeight[] boneWeights { get; set; } = Array.Empty<BoneWeight>();
    /// <summary>The mesh at rest as each bone sees it.</summary>
    public Matrix4x4[] bindposes { get; set; } = Array.Empty<Matrix4x4>();
    public int vertexCount => points.Count;
    public int subMeshCount { get => subs.Length; set { if (subs.Length < value) Array.Resize(ref subs, value); } }

    // What it is drawn with, read as it lies (see MeshValues).
    internal ref readonly MeshValues<Vector3> Points => ref points;
    internal ref readonly MeshValues<Vector3> Sides => ref sides;
    internal ref readonly MeshValues<Vector4> Ways => ref ways;
    internal ref readonly MeshValues<Vector2> Places => ref uvs;
    internal ref readonly MeshValues<Color> Tints => ref tints;
    internal ref readonly MeshValues<int> Corners(int sub) => ref subs[sub];

    public bool HasVertexAttribute(Rendering.VertexAttribute a) => a switch
    {
        Rendering.VertexAttribute.Position => points.Count > 0, Rendering.VertexAttribute.Normal => sides.Count > 0, Rendering.VertexAttribute.Tangent => ways.Count > 0,
        Rendering.VertexAttribute.Color => tints.Count > 0, Rendering.VertexAttribute.TexCoord0 => uvs.Count > 0, _ => more[a - Rendering.VertexAttribute.TexCoord0] is { Length: > 0 },
    };

    internal override Object Copy()
    {
        var c = new Mesh { name = name, bounds = bounds, indexFormat = indexFormat };
        c.points.Fill(points.Span, false); c.sides.Fill(sides.Span, false); c.ways.Fill(ways.Span, false); c.tints.Fill(tints.Span, false); c.uvs.Fill(uvs.Span, false);
        for (int i = 0; i < more.Length; i++) c.more[i] = (Vector4[])more[i]?.Clone();
        c.subMeshCount = subs.Length;
        for (int i = 0; i < subs.Length; i++) c.subs[i].Fill(subs[i].Span, false);
        return c;
    }

    // (What fills it in place waits until the thread that makes what draws it has read what was in it.)
    bool Refilled()
    {
        if (often) Await();
        return often;
    }

    public void SetVertices(Vector3[] v) { points.Set(v); Changed(); }
    public void SetVertices(List<Vector3> v) => points.Fill(v, Refilled());
    public void SetVertices(NativeArray<Vector3> v) => SetVertices(v, 0, v.Length);
    public void SetVertices(NativeArray<Vector3> v, int from, int count) { points.Fill(v.Raw.AsSpan(from, count), Refilled()); Changed(); }
    public void SetNormals(NativeArray<Vector3> v) => SetNormals(v, 0, v.Length);
    public void SetNormals(NativeArray<Vector3> v, int from, int count) => sides.Fill(v.Raw.AsSpan(from, count), Refilled());
    public void SetNormals(Vector3[] v) => sides.Set(v);
    public void SetNormals(List<Vector3> v) => sides.Fill(v, Refilled());
    public void SetTangents(Vector4[] v) => ways.Set(v);
    public void SetTangents(List<Vector4> v) => ways.Fill(v, Refilled());
    public void SetColors(Color[] v) => tints.Set(v);
    public void SetColors(List<Color> v) => tints.Fill(v, Refilled());
    public void SetUVs(int c, List<Vector2> v)
    {
        if (c > 0) { SetUVs(c, v.ToArray()); return; }
        uvs.Fill(v, Refilled());
        Changed();
    }

    public void SetUVs(int c, Vector2[] v)
    {
        if (c == 0) uvs.Set(v); else more[c] = Array.ConvertAll(v, one => new Vector4(one.x, one.y, 0f, 0f));
        Changed();
    }
    public void SetUVs(int c, List<Vector4> v) => SetUVs(c, v.ToArray());
    public void SetUVs(int c, Vector4[] v)
    {
        if (c == 0) uvs.Set(Array.ConvertAll(v, one => new Vector2(one.x, one.y))); else more[c] = v;
        Changed();
    }
    public void SetUVs(int c, NativeArray<Vector4> v) => SetUVs(c, v, 0, v.Length);
    public void SetUVs(int c, NativeArray<Vector4> v, int from, int count) => SetUVs(c, v.Raw.AsSpan(from, count).ToArray());
    public void SetIndices(NativeArray<int> v, int from, int count, MeshTopology of, int sub, bool box = true) => Fill(v.Raw.AsSpan(from, count), sub);

    /// <summary>It will be filled again and again: it keeps the memory it is in.</summary>
    public void MarkDynamic() => often = true;

    public void Clear()
    {
        Await();
        points.Clear(); sides.Clear(); ways.Clear(); uvs.Clear(); tints.Clear();
        Array.Clear(more);
        // (One that is filled again and again has as many each time.)
        if (often) for (int i = 0; i < subs.Length; i++) subs[i].Clear();
        else ForgetSubs();
        Changed();
    }

    void ForgetSubs()
    {
        for (int i = 0; i < subs.Length; i++) subs[i].GiveBack();
        subs = Array.Empty<MeshValues<int>>();
    }

    /// <summary>What draws it is made now, on another thread, and not when it is first seen.</summary>
    public void UploadMeshData(bool noLongerReadable)
    {
        Await();
        if (made.Count > 0 || points.Count == 0) return;
        ahead = Task.Run(() => { for (int sub = 0; sub < subs.Length; sub++) Make(sub); });
    }

    void Await()
    {
        ahead?.Wait();
        ahead = null;
    }

    // What was made of it is made anew, in the same place, so that whatever draws it goes on doing so.
    void Changed() { Await(); LeaveCut(); Changes++; foreach (int sub in made.Keys) stale.Add(sub); }

    void LeaveCut()
    {
        Welded?.Leave(this);
        Welded = null;
    }

    internal override void OnGone()
    {
        Await();
        LeaveCut();
        foreach (var m in made.Values) m.Dispose();
        made.Clear();
        Hulls.Forget(this);
        if (often) { points.GiveBack(); sides.GiveBack(); ways.GiveBack(); uvs.GiveBack(); tints.GiveBack(); ForgetSubs(); }
        base.OnGone();
    }
    public MeshTopology GetTopology(int sub) => MeshTopology.Triangles;
    public void SetTriangles(List<int> t, int sub, bool box = true) => Fill(CollectionsMarshal.AsSpan(t), sub);
    public void SetTriangles(int[] t, int sub, bool box = true) { subMeshCount = Math.Max(subs.Length, sub + 1); subs[sub].Set(t); Changed(); }

    void Fill(ReadOnlySpan<int> t, int sub)
    {
        subMeshCount = Math.Max(subs.Length, sub + 1);
        subs[sub].Fill(t, Refilled());
        Changed();
    }

    public int[] GetTriangles(int sub) => subs[sub].Exact;
    public void GetTriangles(List<int> into, int sub) { into.Clear(); into.AddRange(subs[sub].Span); }
    public void GetVertices(List<Vector3> into) { into.Clear(); into.AddRange(points.Span); }
    public void GetNormals(List<Vector3> into) { into.Clear(); into.AddRange(sides.Span); }
    public void GetTangents(List<Vector4> into) { into.Clear(); into.AddRange(ways.Span); }
    public void GetColors(List<Color> into) { into.Clear(); into.AddRange(tints.Span); }
    public void GetUVs(int c, List<Vector2> into) { into.Clear(); if (c == 0) into.AddRange(uvs.Span); else if (more[c] is { } all) foreach (var one in all) into.Add(new Vector2(one.x, one.y)); }
    public void GetUVs(int c, List<Vector4> into) { into.Clear(); if (c == 0) foreach (var one in uvs.Span) into.Add(new Vector4(one.x, one.y, 0f, 0f)); else if (more[c] is { } all) into.AddRange(all); }
    public uint GetIndexCount(int sub) => (uint)subs[sub].Count;

    /// <summary>Where the corner numbers of a sub-mesh begin among those of all of them.</summary>
    public uint GetIndexStart(int sub)
    {
        int start = 0;
        for (int i = 0; i < sub; i++) start += subs[i].Count;
        return (uint)start;
    }

    /// <summary>Writes a run of corner numbers, all in one sub-mesh. Where they are all the same nothing is drawn of those triangles, and what draws the rest of it stays as it is.</summary>
    public void SetIndexBufferData(int[] numbers, int from, int start, int count, Rendering.MeshUpdateFlags flags = Rendering.MeshUpdateFlags.None)
    {
        int sub = 0;
        for (; start >= subs[sub].Count; sub++) start -= subs[sub].Count;
        numbers.AsSpan(from, count).CopyTo(subs[sub].Span[start..]);
        Await();
        LeaveCut();
        if (!made.TryGetValue(sub, out var one) || stale.Contains(sub)) return;
        if (numbers.AsSpan(from, count).ContainsAnyExcept(numbers[from])) { Changes++; stale.Add(sub); }
        else MeshMaker.Blank(one, start, count);
    }

    public void RecalculateTangents() { }

    public void RecalculateNormals()
    {
        var at = points.Span;
        var side = new Vector3[at.Length];
        foreach (var sub in subs)
        {
            var t = sub.Span;
            for (int i = 0; i < t.Length; i += 3)
            {
                var n = Vector3.Cross(at[t[i + 1]] - at[t[i]], at[t[i + 2]] - at[t[i]]);
                for (int k = 0; k < 3; k++) side[t[i + k]] += n;
            }
        }

        for (int i = 0; i < side.Length; i++) side[i] = side[i].normalized;
        sides.Set(side);
    }

    public void RecalculateBounds()
    {
        if (points.Count == 0) return;
        var b = new Bounds(points.Span[0], Vector3.zero);
        foreach (var p in points.Span) b.Encapsulate(p);
        bounds = b;
    }

    /// <summary>Welds parts of other meshes into this one: all as one sub-mesh, or each as its own.</summary>
    public void CombineMeshes(CombineInstance[] parts, bool asOne, bool placed)
    {
        var welder = new MeshWelder(placed);
        ForgetSubs();
        subMeshCount = asOne ? 1 : parts.Length;
        for (int i = 0; i < parts.Length; i++)
        {
            welder.Add(parts[i]);
            if (!asOne) subs[i].Set(welder.TakeCorners());
        }
        if (asOne) subs[0].Set(welder.TakeCorners());
        points.Set(welder.points.ToArray()); sides.Set(welder.sides.ToArray()); uvs.Set(welder.uvs.ToArray());
        RecalculateBounds();
    }

    /// <summary>One sub-mesh as a Godot mesh, made the first time it is asked for, and made anew in place when the points were changed.</summary>
    internal ArrayMesh Of(int sub, bool ownTangents = false)
    {
        Await();
        if (ownTangents && given.Add(sub) && made.ContainsKey(sub)) stale.Add(sub);
        return made.TryGetValue(sub, out var one) && !stale.Remove(sub) ? one : Make(sub);
    }

    ArrayMesh Make(int sub)
    {
        if (!made.TryGetValue(sub, out var one)) made[sub] = one = new ArrayMesh(); else one.ClearSurfaces();
        MeshMaker.Fill(one, this, sub, often && IsAll(sub), given.Contains(sub));
        return one;
    }

    // Whether no other sub-mesh has anything in it.
    bool IsAll(int sub)
    {
        for (int i = 0; i < subs.Length; i++) if (i != sub && subs[i].Count > 0) return false;
        return true;
    }

    /// <summary>One of its further sets of texture coordinates, from 1 on; empty if it has none.</summary>
    internal Vector4[] More(int channel) => more[channel] ?? Array.Empty<Vector4>();

    /// <summary>What draws it goes on with it as it is now.</summary>
    internal void Refresh()
    {
        if (stale.Count == 0) return;
        foreach (int sub in stale.ToArray()) Of(sub);
    }
}
