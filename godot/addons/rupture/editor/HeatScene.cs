#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using Rupture.Baked;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>Everything in the open scene that heats or can be heated, as stand-ins that Rupture's own code works on. None of it is ever in play.</summary>
sealed class HeatScene : IDisposable
{
    readonly Dictionary<Node3D, UnityEngine.MonoBehaviour> of = new();
    readonly List<BreakableObject> breakables = new();
    readonly HeatSolids solids = new();
    readonly bool melts;                // something in it does, so it matters what stands still

    /// <summary>Initializes a new instance of the <see cref="HeatScene"/> class.</summary>
    /// <param name="root">The root of the scene.</param>
    internal HeatScene(Node root)
    {
        melts = HasMeltable(root);
        Read(root);
        UnityEngine.Physics.SyncTransforms();
    }

    /// <summary>What heats, with its settings.</summary>
    internal List<RuptureHeater> Heaters { get; } = new();

    /// <summary>What melts, with the mesh of it that does.</summary>
    internal List<(RuptureMeltable Node, MeltableObject One, MeshInstance3D Mesh)> Meltables { get; } = new();

    /// <summary>The baked buildings.</summary>
    internal List<(RuptureBuilding Node, BakedBuilding One)> Buildings { get; } = new();

    /// <summary>A number that is another once anything in the scene is, that has to do with heat.</summary>
    internal static int Look(Node root)
    {
        var all = default(HashCode);
        Add(root);
        return all.ToHashCode();

        void Add(Node one)
        {
            if (one is Node3D { Visible: false }) return;
            if (one is RuptureNode node) all.Add(HashCode.Combine(node.Edits, node.GlobalTransform));
            if (one is RuptureFlame flame) all.Add(Burns(flame));
            if (one is RuptureMeshNode mesh) all.Add(HashCode.Combine(mesh.Matter, mesh.Moves, ObjectBody.Look(mesh)));
            if (one is RuptureBuilding building) { all.Add(building.Structure?.Stamp); return; }
            if (one is PhysicsBody3D body) all.Add(body.GlobalTransform);
            foreach (var child in one.GetChildren()) Add(child);
        }
    }

    // (A selected one counts though it is off: many are switched on by the game.)
    static bool Burns(RuptureFlame flame) => flame.Enabled || EditorInterface.Singleton.GetSelection().GetSelectedNodes().Contains(flame);

    void Read(Node one)
    {
        if (one is Node3D { Visible: false }) return;
        switch (one)
        {
            case RuptureFlame flame when Burns(flame): Heaters.Add(Known(flame, (RuptureHeater)flame.Sample())); break;
            case RuptureMeltable melting: Take(melting); break;
            case RuptureObject broken: Take(broken); break;
            case RuptureBuilding building: Take(building); return;
            default: solids.Add(one); break;
        }

        foreach (var child in one.GetChildren()) Read(child);
    }

    T Known<T>(Node3D node, T one)
        where T : UnityEngine.MonoBehaviour
    {
        of[node] = one;
        return one;
    }

    void Take(RuptureMeltable node)
    {
        if (node.Melts() is not { HasSkeleton: false } body) return;
        var one = Known(node, node.Sample(body));
        foreach (var filter in one.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) HeatSolids.Solid(filter.gameObject, filter.sharedMesh);
        // (It is met only once it is switched on. The object itself is not: nothing wakes that has a turn.)
        one.gameObject.SetActive(true);
        Meltables.Add((node, one, body.Meshes[0]));
    }

    void Take(RuptureObject node)
    {
        if (RuptureMeltable.Under(node) != null || node.Sample() is not { } one) return;
        breakables.Add(Known(node, one));
        if (!node.Moves) foreach (var mesh in ObjectBody.Of(node).Meshes) solids.AddMesh(mesh);
    }

    void Take(RuptureBuilding node)
    {
        if (node.Sample() is not { } one) return;
        Buildings.Add((node, Known(node, one)));
        one.transform.SetPositionAndRotation(UnityEngine.Vector3.From(node.GlobalPosition), UnityEngine.Quaternion.From(node.GlobalBasis.GetRotationQuaternion()));
        one.transform.localScale = UnityEngine.Vector3.From(node.GlobalBasis.Scale);
        if (melts) foreach (var part in node.FindChildren("*", nameof(MeshInstance3D), true, false)) if (part is MeshInstance3D { Mesh: not null } mesh) solids.AddMesh(mesh);
    }

    static bool HasMeltable(Node under)
    {
        foreach (var child in under.GetChildren()) if (child is RuptureMeltable || HasMeltable(child)) return true;
        return under is RuptureMeltable;
    }

    /// <summary>What the heat does to one of its nodes, or what a flame does to all it reaches, a sentence for each.</summary>
    internal List<string> Describe(Node3D node)
    {
        var says = new List<string>();
        if (!of.TryGetValue(node, out var one)) return says;
        if (one is RuptureHeater heater) foreach (var reached in Reached(heater)) says.Add(HeatReach.Describe(reached));
        else foreach (var by in Heaters) foreach (var reached in Reached(by)) if (reached.what == one) says.Add($"In the heat of {by.name}: {HeatReach.Describe(reached)}");
        return says;
    }

    List<HeatReach.Reached> Reached(RuptureHeater by) => HeatReach.Of(by, Buildings.ConvertAll(b => b.One), Meltables.ConvertAll(m => m.One), breakables);

    /// <summary>All of it goes.</summary>
    public void Dispose()
    {
        foreach (var one in of.Values) UnityEngine.Object.DestroyImmediate(one.gameObject);
        solids.Dispose();
    }
}
#endif
