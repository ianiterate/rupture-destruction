using System.Collections.Generic;
using Godot;

namespace Rupture.Tests;

/// <summary>Keeps what goes wrong while something runs, that would else only be printed.</summary>
public partial class ErrorCount : Logger
{
    readonly List<string> all = new();

    /// <summary>What went wrong so far.</summary>
    public IReadOnlyList<string> All { get { lock (all) return all.ToArray(); } }

    /// <inheritdoc />
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType == (int)ErrorType.Warning) return;
        lock (all) all.Add($"{(rationale.Length > 0 ? rationale : code)} ({file}:{line})");
    }
}
