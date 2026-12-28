using System.Collections.Generic;
using Godot;

namespace Rupture.Demo;

/// <summary>Bakes the buildings of the demo scenes, after their generators have written them: ../tools/godot-bake.sh. "samples" writes the sample buildings themselves. In the editor the Bake button does it.</summary>
public partial class BakeDemos : Node
{
    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (string scene in OS.GetCmdlineUserArgs())
        {
            if (scene == "samples") { SampleScenes.Write(); continue; }
            string path = $"res://demo/{scene}.tscn";
            var root = GD.Load<PackedScene>(path).Instantiate();        // (never in the tree: nothing of it is in play)
            foreach (var building in Buildings(root)) Bake(building, scene);
            root.Free();
        }

        GetTree().Quit();
    }

    static void Bake(RuptureBuilding building, string scene)
    {
        string to = $"res://demo/{scene}_{building.Name}_baked.res";
        building.Structure = null;
        var saved = ResourceSaver.Save(building.BakeParts(), to, ResourceSaver.SaverFlags.Compress);
        GD.Print($"{to}: {building.Structure.Summary} {(saved == Error.Ok ? "" : saved.ToString())}");
    }

    static IEnumerable<RuptureBuilding> Buildings(Node under)
    {
        if (under is RuptureBuilding one) { yield return one; yield break; }
        foreach (var child in under.GetChildren())
            foreach (var found in Buildings(child)) yield return found;
    }
}
