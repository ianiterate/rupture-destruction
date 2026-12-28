#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>Keeps what the editor made of a node in a file beside its scene.</summary>
static class SavedBeside
{
    /// <summary>Bakes a building and keeps the bake.</summary>
    /// <param name="building">The building.</param>
    internal static void KeepBake(RuptureBuilding building) => KeepBake(building, building.BakeParts());

    /// <summary>Keeps a building's bake.</summary>
    /// <param name="building">The building.</param>
    /// <param name="baked">Its bake.</param>
    internal static void KeepBake(RuptureBuilding building, Resource baked) => Keep(baked, building, "baked");

    /// <summary>Keeps the pieces an object was cut into.</summary>
    /// <param name="one">The object.</param>
    internal static void KeepCut(RuptureObject one) => Keep(one.SavedCut, one, "cut");

    /// <summary>Saves it in the file it has, or in a new one named after the scene and the node.</summary>
    /// <param name="made">What was made.</param>
    /// <param name="of">The node it was made of.</param>
    /// <param name="kind">What it is, at the end of the file's name: "baked".</param>
    static void Keep(Resource made, Node of, string kind)
    {
        string path = made.ResourcePath.Length > 0 && !made.ResourcePath.Contains("::") ? made.ResourcePath : PlaceFor(of, kind, ".res");
        var saved = ResourceSaver.Save(made, path, ResourceSaver.SaverFlags.Compress);
        if (saved == Error.Ok) made.TakeOverPath(path);
        else GD.PushError($"{of.Name}: {kind}, but it could not be kept at {path} ({saved})");
        if (Engine.IsEditorHint()) EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    /// <summary>A file that is not there yet, named after the scene and the node. (In the project's root while the scene is not saved.)</summary>
    /// <param name="of">The node.</param>
    /// <param name="kind">What is kept, at the end of the file's name.</param>
    /// <param name="ending">What the file's name ends in, with its point.</param>
    internal static string PlaceFor(Node of, string kind, string ending)
    {
        string scene = SceneOf(of)?.SceneFilePath ?? "";
        string name = scene.Length > 0 ? $"{scene.GetFile().GetBaseName()}_{of.Name}_{kind}" : $"{of.Name}_{kind}";
        string start = (scene.Length > 0 ? scene.GetBaseDir() : "res://").PathJoin(name);
        int others = 0;
        while (FileAccess.FileExists(Numbered())) others++;
        return Numbered();

        string Numbered() => others == 0 ? start + ending : $"{start}_{others + 1}{ending}";
    }

    // The scene that is open; for a node that is in no tree (see RuptureCommand) the one it was read from.
    static Node SceneOf(Node one)
    {
        if (one.IsInsideTree()) return one.GetTree().EditedSceneRoot;
        while (one.GetParent() is { } above) one = above;
        return one;
    }
}
#endif
