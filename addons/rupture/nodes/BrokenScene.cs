using System;
using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>A scene that holds an object broken by hand or in another program, as the shared code takes it: something switched off that is copied each time it is needed.</summary>
static class BrokenScene
{
    /// <summary>Makes it.</summary>
    /// <param name="scene">The scene: each mesh in it is a piece.</param>
    /// <param name="frame">The object's own node, seen from its first mesh: the scene stands where the node does.</param>
    /// <returns>It, or null if there is no mesh in the scene.</returns>
    internal static GameObject Of(PackedScene scene, Transform3D frame)
    {
        if (scene?.InstantiateOrNull<Node3D>() is not { } root) return null;
        var made = new GameObject(root.Name);
        made.SetActive(false);
        var within = new GameObject(root.Name).transform;
        within.SetParent(made.transform, false);
        within.Lay(frame * root.Transform);
        int pieces = 0;
        foreach (var mesh in Meshes(root)) { Add(mesh, root, within); pieces++; }
        root.Free();
        if (pieces > 0) return made;
        UnityEngine.Object.Destroy(made);
        return null;
    }

    static IEnumerable<MeshInstance3D> Meshes(Node under)
    {
        if (under is MeshInstance3D { Mesh: not null, Visible: true } itself) yield return itself;
        foreach (var child in under.GetChildren()) foreach (var mesh in Meshes(child)) yield return mesh;
    }

    static void Add(MeshInstance3D mesh, Node3D root, Transform within)
    {
        var piece = new GameObject(mesh.Name);
        piece.transform.SetParent(within, false);
        if (mesh != root) piece.transform.Lay(ObjectBody.Seen(mesh, root));
        piece.AddComponent<MeshFilter>().sharedMesh = UnityEngine.MeshReader.Read(mesh.Mesh, mesh.Name);
        var looks = new UnityEngine.Material[mesh.Mesh.GetSurfaceCount()];
        for (int i = 0; i < looks.Length; i++) looks[i] = UnityEngine.Material.Of(mesh.GetActiveMaterial(i) ?? UsualLooks.Plain);
        piece.AddComponent<MeshRenderer>().sharedMaterials = looks;
        // (One that is under a body of its own weighs what that says.)
        if (mesh.GetParent() is RigidBody3D body) piece.AddComponent<Rigidbody>().mass = MathF.Max(0.01f, body.Mass);
    }
}
