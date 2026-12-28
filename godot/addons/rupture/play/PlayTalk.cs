using Godot;

namespace Rupture;

/// <summary>
/// The game's end of the line to the editor it was started from: it says how a node is doing, and does what a button in the inspector asks.
/// In an exported game there is no line, and this does nothing.
/// </summary>
static class PlayTalk
{
    /// <summary>What every message begins with.</summary>
    internal const string Line = "rupture";

    /// <summary>To the game: do this. The scene, the node in it, the method.</summary>
    internal const string Do = "do";

    /// <summary>To the game: how is this node doing? The scene, the node in it.</summary>
    internal const string Ask = "ask";

    /// <summary>To the editor: this is how. The scene, the node in it, the words.</summary>
    internal const string Tell = "tell";

    static bool listens;

    /// <summary>Listens to the editor from now on, if there is one.</summary>
    internal static void Begin()
    {
        if (listens || !EngineDebugger.IsActive()) return;
        listens = true;
        EngineDebugger.RegisterMessageCapture(Line, Callable.From<string, Godot.Collections.Array, bool>(Heard));
    }

    static bool Heard(string message, Godot.Collections.Array of)
    {
        if (message is not (Do or Ask) || of.Count < (message == Do ? 3 : 2)) return false;
        if (Find(((SceneTree)Engine.GetMainLoop()).Root, of[0].AsString())?.GetNodeOrNull(of[1].AsNodePath()) is not { } node || node is not IPlayed played) return true;
        if (message == Do) Obey(node, played, of[2].AsString());
        EngineDebugger.SendMessage($"{Line}:{Tell}", new Godot.Collections.Array { of[0], of[1], played.Doing ?? "" });
        return true;
    }

    /// <summary>Has a node do one of the things it offers; another method is not called.</summary>
    /// <param name="node">The node.</param>
    /// <param name="played">The same.</param>
    /// <param name="method">What it is to do.</param>
    internal static void Obey(Node node, IPlayed played, string method)
    {
        foreach (var one in played.Buttons) if (one.Method == method) node.Call(method);
    }

    // The scene that is open in the editor, wherever it is in the game.
    static Node Find(Node from, string scene)
    {
        if (from.SceneFilePath == scene) return from;
        foreach (var child in from.GetChildren()) if (Find(child, scene) is { } found) return found;
        return null;
    }
}
