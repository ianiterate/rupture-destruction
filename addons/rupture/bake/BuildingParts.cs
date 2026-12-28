using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;
using UnityEngine;

namespace Rupture.Bake;

/// <summary>What a building is put together from: the meshes under its node as elements to cut, and where they stand.</summary>
sealed class BuildingParts
{
    readonly RuptureBuilding building;
    readonly Dictionary<(Godot.Mesh, Vector3Int), UnityEngine.Mesh> seen = new();
    readonly DecorationShare decorations = new();
    readonly List<Bounds> boxes = new();
    readonly List<bool> foundation = new();
    readonly List<(RuptureFoundationBox Box, Transform3D Place)> grounds;

    /// <summary>Initializes a new instance of the <see cref="BuildingParts"/> class: all there is under a building, read.</summary>
    /// <param name="building">The building. It need not be in a scene.</param>
    internal BuildingParts(RuptureBuilding building)
    {
        this.building = building;
        grounds = RuptureFoundationBox.Round(building);
        Gather(building, null, -1);
        if (Elements.Count > 0) decorations.Give(Elements, part => PlaceIn(building, part));
    }

    /// <summary>Its parts.</summary>
    internal List<BakeElement> Elements { get; } = new();

    /// <summary>The node each of them was made from.</summary>
    internal List<MeshInstance3D> From { get; } = new();

    /// <summary>What each of its materials was set on.</summary>
    internal Dictionary<RuptureMaterial, RuptureMatter> Matters { get; } = new();

    /// <summary>What it is made of where nothing else is said.</summary>
    internal RuptureMatter Own => building.Matter ?? RuptureMatter.Concrete;

    /// <summary>What a RuptureElement under a node says of it, or null.</summary>
    internal static RuptureElement MarkOf(Node part)
    {
        foreach (var child in part.GetChildren()) if (child is RuptureElement mark) return mark;
        return null;
    }

    /// <summary>What touches what, and what stands on the ground.</summary>
    internal List<BakeJoint> Joints() => JointFinder.Find(boxes, foundation, MathF.Max(0f, building.ContactGap), building.GroundHeight);

    // (worn: what marks all that is below as decoration; on: the number of the part it is under.)
    void Gather(Node under, RuptureDecoration worn, int on)
    {
        foreach (var child in under.GetChildren())
        {
            var mark = MarkOf(child);
            if (mark is { Ignore: true } || child is RuptureBuilding || child is Node3D { Visible: false }) continue;
            var decoration = RuptureDecoration.On(child) ?? worn;
            int itself = on;
            if (child is MeshInstance3D { Mesh: not null } part)
            {
                if (decoration != null) decorations.Add(part, decoration, on);
                else { itself = Elements.Count; Add(part, mark); }
            }

            Gather(child, decoration, itself);
        }
    }

    void Add(MeshInstance3D part, RuptureElement mark)
    {
        var matter = mark?.Matter ?? Own;
        var material = matter.Named();
        Matters[material] = matter;
        var place = PlaceIn(building, part);
        // A scaled part is cut at its real size: the scale goes into the mesh, the frame keeps where it stands and how it is turned.
        var scale = place.Basis.Scale;
        var key = (part.Mesh, Vector3Int.RoundToInt(UnityEngine.Vector3.From(scale) * 1000f));
        if (!seen.TryGetValue(key, out var mesh)) seen[key] = mesh = Sized(UnityEngine.MeshReader.Read(part.Mesh, part.Name), UnityEngine.Vector3.From(scale));
        var frame = Matrix4x4.TRS(UnityEngine.Vector3.From(place.Origin), UnityEngine.Quaternion.From(place.Basis.Orthonormalized().GetRotationQuaternion()), UnityEngine.Vector3.one);
        var looks = new UnityEngine.Material[mesh.subMeshCount];
        for (int i = 0; i < looks.Length; i++) looks[i] = UnityEngine.Material.Of(part.GetActiveMaterial(i) ?? UsualLooks.Plain);
        bool glass = material.behaviour == BreakBehaviour.Glass;
        var cut = mark?.Cut ?? RuptureElement.CutMode.Auto;
        bool whole = cut == RuptureElement.CutMode.KeepWhole || (cut == RuptureElement.CutMode.Auto && material.behaviour == BreakBehaviour.Ductile);
        int pieces = mark?.Pieces ?? 0;
        var inside = mark?.Inside ?? building.Inside;
        var middle = place * part.Mesh.GetAabb().GetCenter();
        bool held = mark is { Foundation: true } || grounds.Exists(ground => ground.Box.Contains(ground.Place * middle));
        Elements.Add(new BakeElement
        {
            name = part.Name, mesh = mesh, toStructure = frame, uvFrame = frame, material = material, keepSurface = true,
            surface = looks[0], meshMaterials = looks,
            inside = inside != null ? UnityEngine.Material.Of(inside) : looks.Length > 1 ? looks[1] : glass ? looks[0] : UnityEngine.Material.Of(UsualLooks.Broken),
            shareKey = $"{MeshLikeness.Of(mesh)}/{material.GetEntityId()}/{pieces}/{whole}",
            pieces = pieces, whole = whole, smoothCuts = glass || material.behaviour == BreakBehaviour.Fibrous, anchor = held,
        });
        From.Add(part);
        boxes.Add(Geometry.Seen(mesh.bounds, frame));
        foundation.Add(held);
    }

    // Where a part stands in its building. (Step by step, not by way of the world: a building can be baked before it is in a scene.)
    static Transform3D PlaceIn(RuptureBuilding building, Node3D part) => ObjectBody.Seen(part, building);

    static UnityEngine.Mesh Sized(UnityEngine.Mesh mesh, UnityEngine.Vector3 scale)
    {
        if ((scale - UnityEngine.Vector3.one).sqrMagnitude < 1e-8f) return mesh;
        var p = mesh.vertices; var n = mesh.normals;
        for (int i = 0; i < p.Length; i++) p[i] = UnityEngine.Vector3.Scale(p[i], scale);
        for (int i = 0; i < n.Length; i++) n[i] = new UnityEngine.Vector3(n[i].x / scale.x, n[i].y / scale.y, n[i].z / scale.z).normalized;
        mesh.RecalculateBounds();
        return mesh;
    }
}
