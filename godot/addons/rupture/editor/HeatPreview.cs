#if TOOLS
using System.Collections.Generic;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>
/// What the flames of the open scene do, shown in the 3D view before the game runs: meltable objects sag and melt as they will in
/// play, and the parts of baked buildings are coloured by the strength they have left. Nothing in the scene changes.
/// </summary>
[Tool]
public partial class HeatPreview : Node
{
    /// <summary>The longest time it shows, seconds.</summary>
    internal const float Longest = 60f;

    const double Budget = 0.03, LooksEvery = 0.25;      // s of work for each frame, and how often the scene is looked over

    readonly Dictionary<RuptureMeltable, Melting> melts = new();
    readonly Dictionary<RuptureBuilding, LoadsView> coloured = new();
    HeatScene scene;
    int look;
    double since;
    bool drew;

    /// <summary>How many seconds of heat are shown. 0: none.</summary>
    public float Seconds { get; private set; }

    /// <summary>Whether it is still being worked out.</summary>
    public bool IsWorking { get; private set; }

    /// <inheritdoc />
    public override void _EnterTree() => EditorInterface.Singleton.GetSelection().SelectionChanged += Chosen;

    /// <inheritdoc />
    public override void _ExitTree()
    {
        EditorInterface.Singleton.GetSelection().SelectionChanged -= Chosen;
        Drop();
        UnityEngine.Drawn.Free();
    }

    // (Once something is selected that has nothing to do with heat, the scene is seen again as it is.)
    void Chosen()
    {
        foreach (var one in EditorInterface.Singleton.GetSelection().GetSelectedNodes()) if (one is RuptureFlame or RuptureMeltable) return;
        Drop();
    }

    /// <summary>Shows what is so after this many seconds. 0: nothing.</summary>
    /// <param name="seconds">Seconds of heat.</param>
    public void Show(float seconds)
    {
        Seconds = seconds;
        if (seconds <= 0f) Forget();
    }

    /// <summary>What the heat does to one node, or what a flame does to all it reaches, a sentence for each.</summary>
    /// <param name="about">A flame, or something that melts.</param>
    internal List<string> Describe(Node3D about)
    {
        LookOver();
        return scene?.Describe(about) ?? new List<string>();
    }

    /// <summary>The share of an object that has melted in what is shown now; under 0 if it is not shown.</summary>
    /// <param name="one">The object.</param>
    public float MeltedOf(RuptureMeltable one) => melts.TryGetValue(one, out var melt) ? melt.Melted : -1f;

    /// <summary>The lowest point of an object as it is shown now, in the world; that it has at rest if it is not shown.</summary>
    /// <param name="one">The object.</param>
    public float LowestOf(RuptureMeltable one) => melts.TryGetValue(one, out var melt) ? melt.Lowest : float.NaN;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (Seconds > 0f)
        {
            if (since > LooksEvery) LookOver();
            if (scene != null) Follow();
        }

        if (!drew && melts.Count == 0) return;
        foreach (var melt in melts.Values) melt.Paint();
        UnityEngine.Drawn.EndFrame();
        drew = melts.Count > 0;
    }

    // Anything changed: all of it is made anew, and the heat begins from the start.
    void LookOver()
    {
        since = 0;
        if (SceneEdits.Root is not Node3D root) { Drop(); return; }
        int now = HeatScene.Look(root);
        if (scene != null && now == look) return;
        Forget();
        scene?.Dispose();
        look = now;
        UnityEngine.Stage.Scenario = root.GetWorld3D().Scenario;
        scene = new HeatScene(root);
    }

    void Follow()
    {
        IsWorking = false;
        foreach (var (node, one, mesh) in scene.Meltables)
        {
            if (melts.TryGetValue(node, out var melt) && melt.IsPast(Seconds)) { melt.Dispose(); melts.Remove(node); melt = null; }
            if (melt == null && (melt = Melting.Of(one, mesh)) == null) continue;
            melts[node] = melt;
            IsWorking |= melt.Run(scene.Heaters, Seconds, Budget);
        }

        foreach (var (node, one) in scene.Buildings)
        {
            if (!coloured.TryGetValue(node, out var view)) coloured[node] = view = new LoadsView(node);
            view.Show(one, HeatReach.StrengthLeft(one, scene.Heaters, Seconds));
        }
    }

    void Forget()
    {
        foreach (var melt in melts.Values) melt.Dispose();
        melts.Clear();
        foreach (var view in coloured.Values) view.Dispose();
        coloured.Clear();
        IsWorking = false;
    }

    void Drop()
    {
        Seconds = 0f;
        Forget();
        scene?.Dispose();
        scene = null;
    }
}
#endif
