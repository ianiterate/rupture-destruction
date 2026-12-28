#if TOOLS
using System;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>
/// Rupture Impact: what a building would cost the game before it is put in. Select a building, say how many and how many fall at once, try a
/// finer cut or another pattern, and read frame time, memory and file size beside how it is now. Nothing in the scene changes until Apply.
/// </summary>
[Tool]
public partial class ImpactDock : EditorDock
{
    readonly Label of = new() { Text = "Select a RuptureBuilding and press Take Selected.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
    readonly VBoxContainer rest = new() { Visible = false };
    readonly ImpactTable answer = new();
    readonly HBoxContainer after = new() { Visible = false };
    readonly Button apply = Button("Apply", "Puts these cut settings on the building. Bake it afterwards. Undo takes it back.");
    ImpactAsk level, cut, game;
    SpinBox copies, falling, designs, pieceMass, maxPieces, bodies, fps, frame, machine;
    OptionButton pattern;
    CheckBox known;
    RuptureBuilding building;
    ImpactReport now, then;
    SceneEdits edits;

    /// <summary>What was forecast last, with the changes that were tried; null for nothing.</summary>
    internal ImpactReport Shown => then ?? now;

    /// <summary>Makes the dock.</summary>
    /// <param name="edits">What it changes the scene with.</param>
    /// <returns>It.</returns>
    internal static ImpactDock For(SceneEdits edits) => new()
    {
        edits = edits,
        Name = "RuptureImpact",
        Title = "Rupture Impact",
        DefaultSlot = DockSlot.RightUl,
        AvailableLayouts = DockLayout.All,
    };

    /// <inheritdoc />
    public override void _Ready()
    {
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        var all = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(all);
        AddChild(scroll);
        var take = Button("Take Selected", "Works on the RuptureBuilding that is selected. It need not be baked.");
        take.Pressed += TakeSelected;
        foreach (var one in new Control[] { of, take, rest }) all.AddChild(one);
        AskHowMany();
        AskHowCut();
        AskGame();
        var forecast = Button("Forecast", "Works out what this would cost. A building that is not baked like this has a sample of its parts cut, which takes a second or two.");
        forecast.Pressed += WorkOut;
        rest.AddChild(forecast);
        rest.AddChild(answer);
        rest.AddChild(after);
        apply.Pressed += Apply;
        var measure = Button("Measure for Real", "Brings this many down for real, as the building is baked now, in a scene of its own, and writes a report. A game run from the editor is slower than an exported one.");
        measure.Pressed += Measure;
        var copy = Button("Copy", "Copies the forecast as text.");
        copy.Pressed += () => DisplayServer.ClipboardSet(Shown.Summary);
        foreach (var one in new[] { apply, measure, copy }) after.AddChild(one);
    }

    static Button Button(string text, string says) => new() { Text = text, TooltipText = says };

    ImpactAsk Ask(string heading)
    {
        rest.AddChild(new Label { Text = heading, ThemeTypeVariation = "HeaderSmall" });
        var ask = new ImpactAsk();
        ask.Changed += Forget;
        rest.AddChild(ask);
        return ask;
    }

    void AskHowMany()
    {
        level = Ask("In the level");
        copies = level.Number("Buildings", "How many of them stand in the level.", 1, 100, 1);
        falling = level.Number("Fall at once", "How many come down at the same time. This is what frame time depends on most.", 1, 100, 1);
        designs = level.Number("Different designs", "How many different buildings they are. Copies of one share its memory and its file.", 1, 100, 1);
    }

    void AskHowCut()
    {
        cut = Ask("What if it were cut differently");
        pieceMass = cut.Number("Piece Mass", "About how heavy each piece would be. Lower: smaller pieces.", 1, 5000, 1, "kg");
        maxPieces = cut.Number("Max Pieces", "The most pieces one part would be cut into.", 1, 1000, 1);
        pattern = cut.Choice("Pattern", "How the building's own matter would break. Parts with a matter of their own keep theirs.", Enum.GetNames<FracturePattern>());
    }

    void AskGame()
    {
        game = Ask("Your game");
        bodies = game.Number("Max Bodies", "The most loose parts that may move at once. Set it on a RuptureLimits; here you can try another number.", 1, 5000, 10);
        fps = game.Number("Target frame rate", "Frames a second to keep.", 1, 240, 1);
        known = game.Whether("Frame time known", "Off: half the frame is taken for the rest of the game.");
        frame = game.Number("Frame time now", "What a frame takes without any breaking, from the profiler or an exported game.", 0, 100, 0.1, "ms");
        machine = game.Number("Machine, times slower", "How many times slower the machine you make the game for is than an Apple M5 Pro, which the forecast was measured on. Kept in the project's settings.", 0.1, 50, 0.1);
        fps.SetValueNoSignal(60);
    }

    void TakeSelected()
    {
        foreach (var one in EditorInterface.Singleton.GetSelection().GetSelectedNodes())
            for (var up = one; up != null; up = up.GetParent()) if (up is RuptureBuilding found) { Take(found); return; }
        SceneEdits.Complain("Select a RuptureBuilding first.");
    }

    /// <summary>Works on a building from now on, and says what it costs as it is.</summary>
    internal void Take(RuptureBuilding one)
    {
        building = one;
        MakeVisible();
        of.Text = one.Name;
        rest.Visible = true;
        foreach (var ask in new[] { level, cut, game }) ask.Filling = true;
        copies.Value = Math.Max(1, RuptureImpact.CopiesInScene(one, null));
        falling.Value = Math.Min(falling.Value, copies.Value);
        designs.Value = 1;
        pieceMass.Value = one.PieceMass;
        maxPieces.Value = one.MaxPieces;
        pattern.Selected = (int)OwnPattern;
        bodies.Value = RuptureImpact.BodiesInScene;
        machine.Value = RuptureImpact.MachineFactor;
        foreach (var ask in new[] { level, cut, game }) ask.Filling = false;
        WorkOut();
    }

    FracturePattern OwnPattern => (building.Matter ?? RuptureMatter.Concrete).Numbers.style.pattern;

    // (Working it out may have to cut a sample of the building, so it waits for the button.)
    void Forget()
    {
        now = then = null;
        answer.Clear();
        after.Visible = false;
    }

    ImpactPlan Plan() => new()
    {
        building = building,
        copies = (int)copies.Value,
        falling = (int)Math.Min(falling.Value, copies.Value),
        designs = (int)Math.Min(designs.Value, copies.Value),
        maxBodies = (int)bodies.Value == RuptureImpact.BodiesInScene ? 0 : (int)bodies.Value,
        targetFps = (float)fps.Value,
        gameMs = known.ButtonPressed ? (float)frame.Value : -1f,
    };

    /// <summary>What is asked is worked out.</summary>
    internal void WorkOut()
    {
        Forget();
        if (!IsInstanceValid(building)) { rest.Visible = false; of.Text = "Its building is gone. Select another one."; return; }
        RuptureImpact.MachineFactor = (float)machine.Value;
        now = RuptureImpact.Forecast(Plan());
        if (now == null) { of.Text = $"{building.Name} has no parts."; return; }
        var changed = Plan();
        if (!Mathf.IsEqualApprox((float)pieceMass.Value, building.PieceMass)) changed.pieceMass = (float)pieceMass.Value;
        if ((int)maxPieces.Value != building.MaxPieces) changed.maxPieces = (int)maxPieces.Value;
        if (pattern.Selected != (int)OwnPattern) changed.pattern = (FracturePattern)pattern.Selected;
        bool other = changed.pieceMass > 0f || changed.maxPieces > 0 || changed.pattern != null;
        if (other) then = RuptureImpact.Forecast(changed);
        answer.Show(now, then);
        apply.Visible = other;
        after.Visible = true;
    }

    void Apply()
    {
        if (!Mathf.IsEqualApprox((float)pieceMass.Value, building.PieceMass)) edits.Set(building, RuptureBuilding.PropertyName.PieceMass, (float)pieceMass.Value);
        if ((int)maxPieces.Value != building.MaxPieces) edits.Set(building, RuptureBuilding.PropertyName.MaxPieces, (int)maxPieces.Value);
        if (pattern.Selected != (int)OwnPattern) SceneEdits.Complain($"The pattern belongs to the matter. Give {building.Name} a RuptureMatter whose Pattern is {(FracturePattern)pattern.Selected} to use it.");
        WorkOut();
    }

    void Measure() => BenchScene.Play(building, (int)falling.Value, (int)(copies.Value - falling.Value));
}
#endif
