using System;
using Godot;

namespace Rupture;

/// <summary>One thing the scene check found (see <see cref="RuptureChecker"/>).</summary>
public sealed class RuptureFinding
{
    /// <summary>Initializes a new instance of the <see cref="RuptureFinding"/> class.</summary>
    internal RuptureFinding(bool error, string message, Node about, Action<IFixes> fix)
    {
        Error = error;
        Message = message;
        About = about;
        Fix = fix;
    }

    /// <summary>True: it will not work as it is. False: it works, but probably not as meant.</summary>
    public bool Error { get; }

    /// <summary>What is wrong, and what to do about it.</summary>
    public string Message { get; }

    /// <summary>The node it is about; null for the scene as a whole.</summary>
    public Node About { get; }

    /// <summary>Whether one click puts it right. If not, it needs a decision.</summary>
    public bool CanFix => Fix != null;

    /// <summary>Puts it right; null when it needs a decision.</summary>
    internal Action<IFixes> Fix { get; }
}
