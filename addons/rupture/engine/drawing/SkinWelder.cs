using System;
using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>Puts meshes one after another into one, each point with the bones that move it.</summary>
sealed class SkinWelder
{
    readonly List<Vector3> points = new(), sides = new();
    readonly List<Vector2> uvs = new();
    readonly List<BoneWeight> weights = new();
    readonly List<int[]> subs = new();
    readonly List<Transform> bones = new();
    readonly List<Matrix4x4> binds = new();

    /// <summary>All the bones of all the meshes.</summary>
    internal Transform[] Bones => bones.ToArray();

    /// <summary>Whether a mesh says which bones move its points.</summary>
    internal static bool HasWeights(Godot.Mesh mesh)
    {
        if (mesh is not ArrayMesh own) return false;
        for (int sub = 0; sub < own.GetSurfaceCount(); sub++) if ((own.SurfaceGetFormat(sub) & Godot.Mesh.ArrayFormat.FormatBones) != 0) return true;
        return false;
    }

    /// <summary>A mesh that bones move.</summary>
    /// <param name="mesh">It.</param>
    /// <param name="count">How many bones it hangs on.</param>
    /// <param name="bone">Each of them, and the mesh as that bone sees it at rest.</param>
    internal void Add(MeshInstance3D mesh, int count, Func<int, (Transform bone, Matrix4x4 bind)> bone)
    {
        int first = bones.Count;
        for (int i = 0; i < count; i++)
        {
            var (one, bind) = bone(i);
            bones.Add(one);
            binds.Add(bind);
        }

        for (int sub = 0; sub < mesh.Mesh.GetSurfaceCount(); sub++) ReadWeights(mesh.Mesh, sub, first, count);
        Add(MeshReader.Read(mesh.Mesh, mesh.Name));
    }

    /// <summary>A stiff mesh that moves as one with something.</summary>
    /// <param name="mesh">It.</param>
    /// <param name="with">What it moves with; it is where the mesh is.</param>
    internal void Add(MeshInstance3D mesh, Transform with)
    {
        var read = MeshReader.Read(mesh.Mesh, mesh.Name);
        for (int i = 0; i < read.vertexCount; i++) weights.Add(new BoneWeight { boneIndex0 = bones.Count, weight0 = 1f });
        bones.Add(with);
        binds.Add(Matrix4x4.identity);
        Add(read);
    }

    void Add(Mesh read)
    {
        int first = points.Count;
        points.AddRange(read.vertices);
        sides.AddRange(read.normals);
        uvs.AddRange(read.uv);
        for (int sub = 0; sub < read.subMeshCount; sub++) subs.Add(Array.ConvertAll(read.GetTriangles(sub), corner => first + corner));
    }

    void ReadWeights(Godot.Mesh mesh, int sub, int first, int count)
    {
        using var held = new Still<Godot.Collections.Array>(mesh.SurfaceGetArrays(sub));
        var arrays = held.It;
        int n = arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array().Length;
        var by = arrays[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array();
        var share = arrays[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array();
        int each = n > 0 ? by.Length / n : 0;       // four or eight to a point
        var order = new int[each];
        for (int i = 0; i < n; i++)
        {
            for (int k = 0; k < each; k++) order[k] = i * each + k;
            Array.Sort(order, (a, b) => share[b].CompareTo(share[a]));
            weights.Add(Strongest(order));
        }

        // The four that move a point most, and all of it between them.
        BoneWeight Strongest(int[] order)
        {
            float all = 0f;
            for (int k = 0; k < 4 && k < order.Length; k++) all += share[order[k]];
            if (all <= 0f) return new BoneWeight { boneIndex0 = first, weight0 = 1f };
            (int bone, float share) Of(int k) => k < order.Length ? (first + Math.Clamp(by[order[k]], 0, count - 1), share[order[k]] / all) : (first, 0f);
            var (a, b, c, d) = (Of(0), Of(1), Of(2), Of(3));
            return new BoneWeight { boneIndex0 = a.bone, weight0 = a.share, boneIndex1 = b.bone, weight1 = b.share, boneIndex2 = c.bone, weight2 = c.share, boneIndex3 = d.bone, weight3 = d.share };
        }
    }

    /// <summary>All of them as one mesh, in the pose they were made in.</summary>
    internal Mesh Weld(string name)
    {
        var mesh = new Mesh { name = name, boneWeights = weights.ToArray(), bindposes = binds.ToArray() };
        mesh.SetVertices(points);
        mesh.SetNormals(sides);
        mesh.SetUVs(0, uvs);
        for (int sub = 0; sub < subs.Count; sub++) mesh.SetTriangles(subs[sub], sub);
        mesh.RecalculateBounds();
        return mesh;
    }
}
