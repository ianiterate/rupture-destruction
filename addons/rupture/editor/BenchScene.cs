#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>Plays a benchmark from the editor, in a scene of its own: the one that is open stays as it is.</summary>
static class BenchScene
{
    // (In the editor's own folder: nobody has to clear it away.)
    static string Path => ProjectSettings.GlobalizePath("res://").PathJoin(".godot/rupture_benchmark.tscn");

    /// <summary>Measures blocks of concrete, or towers.</summary>
    internal static void Play(bool buildings) => Play(new RuptureBench { Name = "RuptureBench", Buildings = buildings });

    /// <summary>Measures copies of something in the open scene.</summary>
    /// <param name="chosen">A RuptureObject or a baked RuptureBuilding.</param>
    internal static void Play(Node3D chosen)
    {
        if (chosen is RuptureBuilding { Structure: null }) { SceneEdits.Complain($"Press Bake on {chosen.Name} first."); return; }
        if (Of(chosen) is { } template) Play(new RuptureBench { Name = "RuptureBench", Template = template });
        else SceneEdits.Complain($"{chosen.Name} cannot be copied.");
    }

    /// <summary>Measures what a building costs as it was baked last.</summary>
    /// <param name="building">The building.</param>
    /// <param name="falling">How many come down at once.</param>
    /// <param name="others">How many more stand beside them.</param>
    internal static void Play(RuptureBuilding building, int falling, int others)
    {
        if (building.Structure == null) { SceneEdits.Complain("Bake the building first: only a baked one can be measured."); return; }
        if (Of(building) is { } template) Play(new RuptureBench { Name = "RuptureBench", Template = template, BuildingCounts = [falling], StandBy = others, Rubble = [new(1f, 1f)] });
    }

    /// <summary>A node and what is under it as a scene of their own. The node itself stays as it is.</summary>
    /// <param name="one">The node.</param>
    /// <returns>The scene, or null if the engine cannot pack it.</returns>
    internal static PackedScene Of(Node3D one)
    {
        var copy = (Node3D)one.Duplicate();
        copy.Position = Vector3.Zero;
        Own(one, copy, copy, one.Owner);
        var scene = new PackedScene();
        var packed = scene.Pack(copy);
        copy.Free();
        return packed == Error.Ok ? scene : null;
    }

    // What the open scene owns is the copy's now. (What came with a scene of its own stays that one's.)
    static void Own(Node of, Node made, Node root, Node before)
    {
        for (int i = 0; i < of.GetChildCount() && i < made.GetChildCount(); i++)
        {
            var (child, copy) = (of.GetChild(i), made.GetChild(i));
            if (child.Owner == before) copy.Owner = root;
            Own(child, copy, root, before);
        }
    }

    static void Play(RuptureBench bench)
    {
        using var scene = new PackedScene();
        scene.Pack(bench);
        bench.Free();
        var saved = ResourceSaver.Save(scene, Path);
        if (saved == Error.Ok) EditorInterface.Singleton.PlayCustomScene(Path);
        else SceneEdits.Complain($"The benchmark could not be saved: {saved}.");
    }
}
#endif
