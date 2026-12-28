#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>
/// Shows the pieces of the object that is looked at, in its place: from the first cracks to torn apart. It goes on while one of the
/// object's own markers is moved, and stops once something else is selected. Nothing in the scene changes.
/// </summary>
[Tool]
public partial class ObjectPreview : Node
{
    const double LooksEvery = 0.25;     // s

    BrokenPreview shown;
    double since;
    int look;
    bool links;

    /// <summary>The object whose pieces are shown, or were last.</summary>
    internal RuptureObject One { get; private set; }

    /// <summary>How far they are apart, 0 to 1. 0: the object as it is.</summary>
    public float Share { get; private set; }

    /// <summary>Whether it is shown which pieces touch, and which are fixed.</summary>
    public bool Links
    {
        get => links;
        set { links = value; if (Share > 0f) Show(One, Share); }
    }

    /// <summary>How many pieces are shown; 0 if it could not be cut.</summary>
    internal int Count => shown?.Count ?? 0;

    /// <inheritdoc />
    public override void _EnterTree() => EditorInterface.Singleton.GetSelection().SelectionChanged += Chosen;

    /// <inheritdoc />
    public override void _ExitTree()
    {
        EditorInterface.Singleton.GetSelection().SelectionChanged -= Chosen;
        End();
    }

    /// <summary>The object that a node is, or that it is a marker of; null if it is neither.</summary>
    internal static RuptureObject ObjectOf(GodotObject node) => node as RuptureObject ?? (node as Marker3D)?.GetParentOrNull<RuptureObject>();

    // (The handles are drawn of what is selected only: of the last one, they go.)
    void Chosen()
    {
        RuptureObject now = null;
        foreach (var node in EditorInterface.Singleton.GetSelection().GetSelectedNodes()) now ??= ObjectOf(node);
        if (now == One) { now?.Redraw(); return; }
        End();
        if (IsInstanceValid(One)) One.Redraw();
        One = now;
        One?.Redraw();
    }

    /// <summary>Shows the pieces; at 0 the object as it is.</summary>
    /// <param name="one">The object.</param>
    /// <param name="share">Up to a quarter the cracks open, to 1 it is torn apart.</param>
    public void Show(RuptureObject one, float share)
    {
        if (one != One || share <= 0f || shown is { IsStale: true }) End();
        One = one;
        Share = share;
        if (share <= 0f) return;
        shown ??= new BrokenPreview(one);
        shown.Show(share);
        shown.ShowLinks(links && one.Asks<BreakableObject>().holdTogether);
    }

    // While it is looked at, another setting cuts it anew. (Not at every step of a slider that is being dragged.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < LooksEvery || !IsInstanceValid(One) || !One.IsInsideTree()) return;
        since = 0;
        int now = One.Look();
        if (now == look) return;
        look = now;
        One.Redraw();
        if (Share > 0f) Show(One, Share);
    }

    void End()
    {
        shown?.Dispose();
        shown = null;
        Share = 0f;
    }
}
#endif
