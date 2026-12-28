#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>On top of an object in the inspector: how it will break, its pieces from the first cracks to torn apart, and what can be done with them.</summary>
[Tool]
public partial class ObjectPanel : VBoxContainer
{
    const double LooksEvery = 0.25;      // s

    readonly HSlider tear = new() { MinValue = 0, MaxValue = 1, Step = 0.01, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    readonly CheckBox links = new() { Text = "Show Links", TooltipText = "With Hold Together, while the pieces are shown: which of them touch (green), and which are fixed (orange): those inside a RuptureFoundationBox or, with none, those at its base." };
    readonly Label about = new(), says = new(), kept = new();
    readonly ObjectWords words = new();
    int looked;
    double since;

    /// <summary>The object it is for.</summary>
    public RuptureObject Broken { get; set; }

    /// <summary>What shows its pieces.</summary>
    public ObjectPreview Pieces { get; set; }

    /// <summary>What changes the scene, so that it can be undone.</summary>
    internal SceneEdits Edits { get; set; }

    /// <summary>What it says of the pieces that are shown.</summary>
    public string Says => says.Text;

    /// <summary>What it says of how the object will break.</summary>
    public string About => about.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (var label in new[] { about, says, kept }) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var row = new HBoxContainer { TooltipText = "Shows the pieces it breaks into, in its place: a little and the cracks open, further and it is torn apart. The faces that breaking opens are orange. Only a look: nothing is changed." };
        row.AddChild(new Label { Text = "Preview pieces" });
        tear.SetValueNoSignal(Pieces.One == Broken ? Pieces.Share : 0f);
        tear.ValueChanged += share => Preview((float)share);
        row.AddChild(tear);
        links.SetPressedNoSignal(Pieces.Links);
        links.Toggled += on => Pieces.Links = on;
        foreach (var one in new Control[] { about, row, says, links, new ObjectButtons { Broken = Broken, Edits = Edits }, kept, new HSeparator() }) AddChild(one);
        Say();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < LooksEvery || !IsInstanceValid(Broken) || !Broken.IsInsideTree()) return;
        since = 0;
        SayOfPieces();
        if (looked != Broken.Look()) Say();
    }

    /// <summary>Shows the pieces; at 0 the object as it is.</summary>
    /// <param name="share">Up to a quarter the cracks open, to 1 it is torn apart.</param>
    public void Preview(float share)
    {
        Pieces.Show(Broken, share);
        tear.SetValueNoSignal(share);
        SayOfPieces();
    }

    void SayOfPieces()
    {
        says.Visible = Pieces.Share > 0f;
        links.Visible = says.Visible && Broken.Asks<BreakableObject>().holdTogether;
        if (says.Visible) says.Text = Pieces.Count > 0 ? $"{Pieces.Count} pieces shown." : "It could not be cut. Is there a mesh under it that is closed and has thickness?";
    }

    void Say()
    {
        looked = Broken.Look();
        about.Text = words.Of(Broken);
        about.Visible = about.Text.Length > 0;
        SayOfPieces();
        kept.Visible = Broken.SavedCut != null;
        if (kept.Visible) kept.Text = Broken.IsCutUpToDate() ? $"Saved: {Broken.SavedCut.Summary}." : "The saved cut is out of date: the object has changed since. Save it again.";
    }
}
#endif
