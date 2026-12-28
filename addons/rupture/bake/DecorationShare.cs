using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;
using UnityEngine;

namespace Rupture.Bake;

/// <summary>Gives the decoration of a building (see <see cref="RuptureDecoration"/>) to the parts it sits on.</summary>
sealed class DecorationShare
{
    readonly List<(MeshInstance3D mesh, float wholeBelow, int on)> found = new();
    readonly Dictionary<Godot.Mesh, UnityEngine.Mesh> read = new();

    /// <summary>A mesh is decoration.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="mark">What marks it.</param>
    /// <param name="on">The number of the part it is under; below zero, and it goes to the nearest.</param>
    internal void Add(MeshInstance3D mesh, RuptureDecoration mark, int on) => found.Add((mesh, mark.WholeBelow, on));

    /// <summary>Gives each of them to its part.</summary>
    /// <param name="elements">The parts of the building.</param>
    /// <param name="placeOf">Where a mesh stands in the building.</param>
    internal void Give(List<BakeElement> elements, Func<Node3D, Transform3D> placeOf)
    {
        foreach (var (part, wholeBelow, on) in found)
        {
            if (!read.TryGetValue(part.Mesh, out var mesh)) read[part.Mesh] = mesh = UnityEngine.MeshReader.Read(part.Mesh, part.Name);
            var place = Matrix4x4.From(placeOf(part));
            var element = elements[on >= 0 ? on : NearestElement.To(place.MultiplyPoint3x4(mesh.bounds.center), elements)];
            var looks = new UnityEngine.Material[mesh.subMeshCount];
            for (int i = 0; i < looks.Length; i++) looks[i] = UnityEngine.Material.Of(part.GetActiveMaterial(i) ?? UsualLooks.Plain);
            (element.decorations ??= new List<BakeDecoration>()).Add(new BakeDecoration { mesh = mesh, materials = looks, toElement = element.toStructure.inverse * place, wholeBelow = wholeBelow });
        }
    }
}
