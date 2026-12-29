using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Unity.Collections;

namespace UnityEngine;

public sealed class Mesh : Object
{
    Vector3[] points = Array.Empty<Vector3>(), sides = Array.Empty<Vector3>();
    Vector4[] ways = Array.Empty<Vector4>();
    Vector2[] uvs = Array.Empty<Vector2>();
    readonly Vector4[][] more = new Vector4[8][];       // its further sets of texture coordinates, from 1 on
    bool often;                                         // its points move from frame to frame
    Task ahead;                                         // what draws it is being made on another thread
    Color[] tints = Array.Empty<Color>();
    readonly List<int[]> subs = new();
    readonly Dictionary<int, ArrayMesh> made = new();
    readonly HashSet<int> stale = new(), given = new();     // (given: those that are drawn with the tangents that were set)
    public Bounds bounds;
    public Rendering.IndexFormat indexFormat;
    /// <summary>Whether its points can be asked for: not those of a mesh that only stands for one of the game's.</summary>
    public bool isReadable { get; internal set; } = true;
    /// <summary>Another number each time its points or triangles were changed.</summary>
    internal int Changes { get; private set; }
    public Vector3[] vertices { get => points; set => points = value; }
    public Vector3[] normals { get => sides; set => sides = value; }
    public Vector4[] tangents { get => ways; set => ways = value; }
    public Vector2[] uv { get => uvs; set => uvs = value ?? Array.Empty<Vector2>(); }
    public Color[] colors { get => tints; set => tints = value; }
    public int[] triangles { get => subs.Count == 1 ? subs[0] : subs.SelectMany(sub => sub).ToArray(); set { subs.Clear(); subs.Add(value); } }
    /// <summary>Which bones move each point.</summary>
    public BoneWeight[] boneWeights { get; set; } = Array.Empty<BoneWeight>();
    /// <summary>The mesh at rest as each bone sees it.</summary>
    public Matrix4x4[] bindposes { get; set; } = Array.Empty<Matrix4x4>();
    public int vertexCount => points.Length;
    public int subMeshCount { get => subs.Count; set { while (subs.Count < value) subs.Add(Array.Empty<int>()); } }

    public bool HasVertexAttribute(Rendering.VertexAttribute a) => a switch
    {
        Rendering.VertexAttribute.Position => points.Length > 0, Rendering.VertexAttribute.Normal => sides.Length > 0, Rendering.VertexAttribute.Tangent => ways.Length > 0,
        Rendering.VertexAttribute.Color => tints.Length > 0, Rendering.VertexAttribute.TexCoord0 => uvs.Length > 0, _ => more[a - Rendering.VertexAttribute.TexCoord0] is { Length: > 0 },
    };

    internal override Object Copy()
    {
        var c = new Mesh { name = name, bounds = bounds, indexFormat = indexFormat, points = (Vector3[])points.Clone(), sides = (Vector3[])sides.Clone(), ways = (Vector4[])ways.Clone(), tints = (Color[])tints.Clone(), uvs = (Vector2[])uvs.Clone() };
        for (int i = 0; i < more.Length; i++) c.more[i] = (Vector4[])more[i]?.Clone();
        foreach (var sub in subs) c.subs.Add((int[])sub.Clone());
        return c;
    }

    public void SetVertices(Vector3[] v) { points = v; Changed(); }
    public void SetVertices(List<Vector3> v) => points = v.ToArray();
    public void SetVertices(NativeArray<Vector3> v) => SetVertices(v, 0, v.Length);
    public void SetVertices(NativeArray<Vector3> v, int from, int count) => SetVertices(v.Raw.AsSpan(from, count).ToArray());
    public void SetNormals(NativeArray<Vector3> v) => SetNormals(v, 0, v.Length);
    public void SetNormals(NativeArray<Vector3> v, int from, int count) => sides = v.Raw.AsSpan(from, count).ToArray();
    public void SetNormals(Vector3[] v) => sides = v;
    public void SetNormals(List<Vector3> v) => sides = v.ToArray();
    public void SetTangents(Vector4[] v) => ways = v;
    public void SetTangents(List<Vector4> v) => ways = v.ToArray();
    public void SetColors(Color[] v) => tints = v;
    public void SetColors(List<Color> v) => tints = v.ToArray();
    public void SetUVs(int c, List<Vector2> v) => SetUVs(c, v.ToArray());
    public void SetUVs(int c, Vector2[] v)
    {
        if (c == 0) uvs = v; else more[c] = Array.ConvertAll(v, one => new Vector4(one.x, one.y, 0f, 0f));
        Changed();
    }
    public void SetUVs(int c, List<Vector4> v) => SetUVs(c, v.ToArray());
    public void SetUVs(int c, Vector4[] v)
    {
        if (c == 0) uvs = Array.ConvertAll(v, one => new Vector2(one.x, one.y)); else more[c] = v;
        Changed();
    }
    public void SetUVs(int c, NativeArray<Vector4> v) => SetUVs(c, v, 0, v.Length);
    public void SetUVs(int c, NativeArray<Vector4> v, int from, int count) => SetUVs(c, v.Raw.AsSpan(from, count).ToArray());
    public void SetIndices(NativeArray<int> v, int from, int count, MeshTopology of, int sub, bool box = true) => SetTriangles(v.Raw.AsSpan(from, count).ToArray(), sub, box);
    public void MarkDynamic() => often = true;

    public void Clear()
    {
        points = sides = Array.Empty<Vector3>();
        ways = Array.Empty<Vector4>();
        uvs = Array.Empty<Vector2>();
        tints = Array.Empty<Color>();
        Array.Clear(more);
        subs.Clear();
        Changed();
    }

    /// <summary>What draws it is made now, on another thread, and not when it is first seen.</summary>
    public void UploadMeshData(bool noLongerReadable)
    {
        Await();
        if (made.Count > 0 || points.Length == 0) return;
        ahead = Task.Run(() => { for (int sub = 0; sub < subs.Count; sub++) Make(sub); });
    }

    void Await()
    {
        ahead?.Wait();
        ahead = null;
    }

    // What was made of it is made anew, in the same place, so that whatever draws it goes on doing so.
    void Changed() { Await(); Changes++; foreach (int sub in made.Keys) stale.Add(sub); }

    internal override void OnGone()
    {
        Await();
        foreach (var m in made.Values) m.Dispose();
        made.Clear();
        Hulls.Forget(this);
        base.OnGone();
    }
    public MeshTopology GetTopology(int sub) => MeshTopology.Triangles;
    public void SetTriangles(List<int> t, int sub, bool box = true) => SetTriangles(t.ToArray(), sub, box);
    public void SetTriangles(int[] t, int sub, bool box = true) { subMeshCount = Math.Max(subs.Count, sub + 1); subs[sub] = t; Changed(); }
    public int[] GetTriangles(int sub) => subs[sub];
    public void GetTriangles(List<int> into, int sub) { into.Clear(); into.AddRange(subs[sub]); }
    public void GetVertices(List<Vector3> into) { into.Clear(); into.AddRange(points); }
    public void GetNormals(List<Vector3> into) { into.Clear(); into.AddRange(sides); }
    public void GetTangents(List<Vector4> into) { into.Clear(); into.AddRange(ways); }
    public void GetColors(List<Color> into) { into.Clear(); into.AddRange(tints); }
    public void GetUVs(int c, List<Vector2> into) { into.Clear(); if (c == 0) into.AddRange(uvs); else if (more[c] is { } all) foreach (var one in all) into.Add(new Vector2(one.x, one.y)); }
    public void GetUVs(int c, List<Vector4> into) { into.Clear(); if (c == 0) foreach (var one in uvs) into.Add(new Vector4(one.x, one.y, 0f, 0f)); else if (more[c] is { } all) into.AddRange(all); }
    public uint GetIndexCount(int sub) => (uint)subs[sub].Length;

    /// <summary>Where the corner numbers of a sub-mesh begin among those of all of them.</summary>
    public uint GetIndexStart(int sub)
    {
        int start = 0;
        for (int i = 0; i < sub; i++) start += subs[i].Length;
        return (uint)start;
    }

    /// <summary>Writes a run of corner numbers, all in one sub-mesh. Where they are all the same nothing is drawn of those triangles, and what draws the rest of it stays as it is.</summary>
    public void SetIndexBufferData(int[] numbers, int from, int start, int count, Rendering.MeshUpdateFlags flags = Rendering.MeshUpdateFlags.None)
    {
        int sub = 0;
        for (; start >= subs[sub].Length; sub++) start -= subs[sub].Length;
        Array.Copy(numbers, from, subs[sub], start, count);
        Await();
        if (!made.TryGetValue(sub, out var one) || stale.Contains(sub)) return;
        if (numbers.AsSpan(from, count).ContainsAnyExcept(numbers[from])) { Changes++; stale.Add(sub); }
        else MeshMaker.Blank(one, start, count);
    }

    public void RecalculateTangents() { }

    public void RecalculateNormals()
    {
        sides = new Vector3[points.Length];
        foreach (var t in subs)
            for (int i = 0; i < t.Length; i += 3)
            {
                var n = Vector3.Cross(points[t[i + 1]] - points[t[i]], points[t[i + 2]] - points[t[i]]);
                for (int k = 0; k < 3; k++) sides[t[i + k]] += n;
            }
        for (int i = 0; i < sides.Length; i++) sides[i] = sides[i].normalized;
    }

    public void RecalculateBounds()
    {
        if (points.Length == 0) return;
        var b = new Bounds(points[0], Vector3.zero);
        foreach (var p in points) b.Encapsulate(p);
        bounds = b;
    }

    /// <summary>Welds parts of other meshes into this one: all as one sub-mesh, or each as its own.</summary>
    public void CombineMeshes(CombineInstance[] parts, bool asOne, bool placed)
    {
        var welder = new MeshWelder(placed);
        subs.Clear();
        foreach (var part in parts)
        {
            welder.Add(part);
            if (!asOne) subs.Add(welder.TakeCorners());
        }
        if (asOne) subs.Add(welder.TakeCorners());
        points = welder.points.ToArray(); sides = welder.sides.ToArray(); uvs = welder.uvs.ToArray();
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
        for (int i = 0; i < subs.Count; i++) if (i != sub && subs[i].Length > 0) return false;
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
