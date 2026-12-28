#if TOOLS
using System;
using Godot;

namespace Rupture.EditorSide;

/// <summary>On top of a building in the inspector: whether it is baked, the button that does it, and its pieces pulled apart.</summary>
[Tool]
public partial class BakePanel : VBoxContainer
{
    const double LooksEvery = 1.0;      // s

    Label state;
    double since;
    PiecesPreview preview;

    /// <summary>The building it is for.</summary>
    public RuptureBuilding Building { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        var bake = new Button { Text = "Bake", TooltipText = "Cuts the parts under this building into pieces and works out what holds what. Do it again after changing them." };
        bake.Pressed += Bake;
        AddChild(bake);
        state = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(state);
        var row = new HBoxContainer { TooltipText = "Shows the pieces it breaks into, pulled apart. Only a look: nothing is changed." };
        row.AddChild(new Label { Text = "Preview pieces" });
        var apart = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        apart.ValueChanged += Pull;
        row.AddChild(apart);
        AddChild(row);
        AddChild(new HSeparator());
        Say();
    }

    /// <inheritdoc />
    public override void _ExitTree() => EndPreview();

    // (Its parts are looked over once in a while: that they moved is told to nobody.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < LooksEvery || !IsInstanceValid(Building)) return;
        since = 0;
        Say();
    }

    void Say()
    {
        if (Building.Structure is not { Data.Length: > 0 } baked) state.Text = "Not baked yet. Put the parts under it, each wall, column and slab a MeshInstance3D of its own, and press Bake.";
        else state.Text = RuptureChecker.IsOutOfDate(Building) ? "Its parts changed since it was baked, so it breaks as it was before. Press Bake." : baked.Summary;
    }

    /// <summary>Bakes the building and keeps the result beside its scene.</summary>
    public void Bake()
    {
        EndPreview();
        try
        {
            var baked = Building.BakeParts();
            SavedBeside.KeepBake(Building, baked);
            Say();
        }
        catch (Exception e) when (e is InvalidOperationException or OperationCanceledException) { state.Text = e.Message; }
    }

    void Pull(double share) => Preview((float)share);

    /// <summary>Shows the pieces pulled apart; at 0 the building as it is.</summary>
    /// <param name="share">How far, 0 to 1.</param>
    public void Preview(float share)
    {
        if (share <= 0f) { EndPreview(); return; }
        if (Building.Structure?.Read() is not { } baked) { Say(); return; }
        preview ??= new PiecesPreview(Building, baked);
        preview.Pull(share);
    }

    void EndPreview()
    {
        preview?.Dispose();
        preview = null;
    }
}
#endif
