#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>The editor's end of the line to the game it plays: it asks how a node is doing, and has it do what a button says.</summary>
[Tool]
public partial class PlayLink : EditorDebuggerPlugin
{
    string about, says;

    /// <summary>Whether a game runs that was started from here.</summary>
    internal bool IsPlaying => Game != null;

    EditorDebuggerSession Game
    {
        get
        {
            foreach (var one in GetSessions()) if (one.As<EditorDebuggerSession>() is { } session && session.IsActive()) return session;
            return null;
        }
    }

    /// <inheritdoc />
    public override bool _HasCapture(string capture) => capture == PlayTalk.Line;

    /// <inheritdoc />
    public override bool _Capture(string message, Godot.Collections.Array data, int sessionId)
    {
        if (message != $"{PlayTalk.Line}:{PlayTalk.Tell}") return false;
        about = data[1].AsString();
        says = data[2].AsString();
        return true;
    }

    /// <summary>What a node last said it is doing; it is asked again. Null: no answer yet, or it is not in the game that runs.</summary>
    /// <param name="node">The node, as it is in the open scene.</param>
    internal string Doing(Node node)
    {
        string path = Send(PlayTalk.Ask, node);
        return path == about ? says : null;
    }

    /// <summary>Has a node in the game do something.</summary>
    /// <param name="node">The node, as it is in the open scene.</param>
    /// <param name="method">What.</param>
    internal void Have(Node node, string method) => Send(PlayTalk.Do, node, method);

    string Send(string what, Node node, string method = "")
    {
        if (Game is not { } game || SceneEdits.Root is not { } root || !root.IsAncestorOf(node) && root != node) return "";
        var path = root.GetPathTo(node);
        game.SendMessage($"{PlayTalk.Line}:{what}", new Godot.Collections.Array { root.SceneFilePath, path, method });
        return path;
    }
}
#endif
