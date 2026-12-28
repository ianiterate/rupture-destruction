using System;
using System.Collections.Generic;

namespace UnityEngine;

/// <summary>The game's own meshes that move with a skeleton, as one. The game goes on drawing them, like a <see cref="TheirRenderer"/>'s.</summary>
sealed class SkinnedMeshRenderer : Renderer
{
    readonly List<TheirMesh> theirs = new();
    (int bone, Bounds box)[] boxes;     // round what each bone moves most, in the bone's own space

    /// <summary>All of them in their rest pose, one after another.</summary>
    internal Mesh sharedMesh { get; set; }
    /// <summary>What moves them: one for each of the mesh's bind poses.</summary>
    internal Transform[] bones { get; set; } = Array.Empty<Transform>();

    public override Rendering.ShadowCastingMode shadowCastingMode { get => theirs[0].Shadow; set => shadows = value; }

    /// <summary>Round it in the pose it is in now.</summary>
    public override Bounds bounds
    {
        get
        {
            boxes ??= Boxes();
            if (boxes.Length == 0) return base.bounds;
            var all = Rupture.Geometry.Across(boxes[0].box, bones[boxes[0].bone].localToWorldMatrix);
            foreach (var (bone, box) in boxes) all.Encapsulate(Rupture.Geometry.Across(box, bones[bone].localToWorldMatrix));
            return all;
        }
    }

    public override Bounds localBounds => sharedMesh.bounds;

    internal void Take(Godot.MeshInstance3D one, Material plain)
    {
        var mesh = new TheirMesh(one);
        theirs.Add(mesh);
        var looks = new List<Material>(sharedMaterials);
        looks.AddRange(mesh.Looks(plain));
        sharedMaterials = looks.ToArray();
    }

    internal override void OnShown() { foreach (var one in theirs) one.Show(isActiveAndEnabled); }

    /// <summary>Its points as the bones have them now, in its own space and before its own size: so whatever size it has is still to come.</summary>
    internal void BakeMesh(Mesh into, bool scaled)
    {
        var places = new Matrix4x4[bones.Length];
        var toHere = transform.worldToLocalMatrix;
        for (int b = 0; b < places.Length; b++) places[b] = toHere * bones[b].localToWorldMatrix * sharedMesh.bindposes[b];
        var from = sharedMesh.vertices;
        var sides = sharedMesh.normals;
        var weights = sharedMesh.boneWeights;
        var points = new Vector3[from.Length];
        var turned = new Vector3[from.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var w = weights[i];
            points[i] = places[w.boneIndex0].MultiplyPoint3x4(from[i]) * w.weight0 + places[w.boneIndex1].MultiplyPoint3x4(from[i]) * w.weight1
                + places[w.boneIndex2].MultiplyPoint3x4(from[i]) * w.weight2 + places[w.boneIndex3].MultiplyPoint3x4(from[i]) * w.weight3;
            turned[i] = places[w.boneIndex0].MultiplyVector(sides[i]).normalized;
        }

        into.SetVertices(points);
        into.SetNormals(turned);
        into.SetUVs(0, sharedMesh.uv);
        for (int sub = 0; sub < sharedMesh.subMeshCount; sub++) into.SetTriangles(sharedMesh.GetTriangles(sub), sub);
        into.RecalculateBounds();
    }

    /// <summary>The points that each bone moves most, in the bone's own space. Null: none.</summary>
    internal List<Vector3>[] PointsOfBones()
    {
        var of = new List<Vector3>[bones.Length];
        var points = sharedMesh.vertices;
        var weights = sharedMesh.boneWeights;
        for (int i = 0; i < points.Length; i++)
        {
            int b = weights[i].boneIndex0;
            (of[b] ??= new List<Vector3>()).Add(sharedMesh.bindposes[b].MultiplyPoint3x4(points[i]));
        }

        return of;
    }

    (int bone, Bounds box)[] Boxes()
    {
        var found = new List<(int bone, Bounds box)>();
        var of = PointsOfBones();
        for (int b = 0; b < of.Length; b++)
        {
            if (of[b] is not { } points) continue;
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) box.Encapsulate(p);
            found.Add((b, box));
        }

        return found.ToArray();
    }
}
