#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>What a zone does to the buildings it reaches, before the game plays: worked out on stand-ins that are never in the scene, and drawn over the buildings.</summary>
sealed class FieldPreview : IDisposable
{
    readonly RuptureZone zone;
    readonly UnityEngine.GameObject standIn;
    readonly RuptureField[] field;
    readonly List<(RuptureBuilding of, FieldTrial trial, LoadsView view)> reached = new();

    /// <summary>Initializes a new instance of the <see cref="FieldPreview"/> class, for the zone and the buildings as they are set now.</summary>
    /// <param name="zone">The zone.</param>
    /// <param name="scene">The scene it is in.</param>
    internal FieldPreview(RuptureZone zone, Node scene)
    {
        this.zone = zone;
        var made = zone.SampleField();
        standIn = made.gameObject;
        field = new[] { made };
        Ends = made.Ends;
        Find(scene, made);
    }

    /// <summary>When the zone has done all it does, s after it began. Without end: until it is stopped.</summary>
    internal float Ends { get; }

    /// <summary>What it does to each building it reaches.</summary>
    internal IEnumerable<FieldTrial> Trials { get { foreach (var (_, trial, _) in reached) yield return trial; } }

    /// <summary>The buildings it reaches that are not baked yet: they have no parts to colour.</summary>
    internal List<RuptureBuilding> Unbaked { get; } = new();

    // Whether it comes to any part of a building that need not be baked.
    static bool Reaches(RuptureField made, RuptureBuilding building)
    {
        var part = new UnityEngine.GameObject("Part");
        bool reaches = false;
        foreach (var node in building.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (node is not MeshInstance3D mesh) continue;
            var (at, box) = (ObjectBody.InScene(mesh), mesh.GetAabb());
            part.transform.position = UnityEngine.Vector3.From(at * box.GetCenter());
            var size = box.Size * at.Basis.Scale.Abs();
            reaches = made.ReachesEver(new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.From(size)), part.transform);
            if (reaches) break;
        }

        UnityEngine.Object.DestroyImmediate(part);
        return reaches;
    }

    void Find(Node under, RuptureField made)
    {
        if (under is RuptureBuilding { Structure: not { Data.Length: > 0 } } bare && bare.IsVisibleInTree() && Reaches(made, bare)) Unbaked.Add(bare);
        else if (under is RuptureBuilding building && building.IsVisibleInTree() && building.Sample() is { } copy)
        {
            building.Place(copy.transform);
            if (made.ReachesEver(copy.structure.bounds, copy.transform)) reached.Add((building, new FieldTrial(copy), new LoadsView(building)));
            else UnityEngine.Object.DestroyImmediate(copy.gameObject);
        }

        foreach (var child in under.GetChildren()) Find(child, made);
    }

    /// <summary>Shows what the zone has done by some time after it began.</summary>
    /// <param name="seconds">That time, s.</param>
    internal void Show(float seconds)
    {
        zone.ShownAt = seconds;
        foreach (var (_, trial, view) in reached)
        {
            trial.Work(field, seconds);
            view.Show(trial);
        }
    }

    /// <summary>What comes of it, a line for each building.</summary>
    internal string Text()
    {
        if (reached.Count == 0) return Unbaked.Count > 0 ? "" : "It reaches no building. Loose things move in play only.";
        var lines = new List<string>();
        foreach (var (of, trial, _) in reached) lines.Add(trial.Text(of.Name));
        return string.Join("\n", lines);
    }

    /// <summary>The scene is seen again as it is.</summary>
    public void Dispose()
    {
        if (GodotObject.IsInstanceValid(zone)) zone.ShownAt = -1f;
        foreach (var (_, trial, view) in reached)
        {
            view.Dispose();
            trial.Dispose();
            if (trial.Copy) UnityEngine.Object.DestroyImmediate(trial.Copy.gameObject);
        }

        reached.Clear();
        UnityEngine.Object.DestroyImmediate(standIn);
    }
}
#endif
