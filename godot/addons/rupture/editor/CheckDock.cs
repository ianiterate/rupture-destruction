#if TOOLS
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>Lists what will not break as it is meant to in the open scene (see <see cref="RuptureChecker"/>), selects what each is about, and fixes the simple ones with a click.</summary>
[Tool]
public partial class CheckDock : EditorDock
{
    readonly VBoxContainer list = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    readonly Label says = new() { Text = "Press Check Scene.", AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    IReadOnlyList<RuptureFinding> found = System.Array.Empty<RuptureFinding>();
    SceneEdits edits;

    /// <summary>What it says of the scene as a whole.</summary>
    public string Says => says.Text;

    /// <summary>Makes the dock.</summary>
    /// <param name="edits">What it fixes the scene with.</param>
    /// <returns>It.</returns>
    internal static CheckDock For(SceneEdits edits) => new()
    {
        edits = edits,
        Name = "RuptureCheck",
        Title = "Rupture Check",
        DefaultSlot = DockSlot.Bottom,
        AvailableLayouts = DockLayout.All,
    };

    /// <inheritdoc />
    public override void _Ready()
    {
        var all = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        var row = new HBoxContainer();
        var button = new Button { Text = "Check Scene", TooltipText = "Looks through the open scene for what will not break as it is meant to." };
        button.Pressed += Check;
        row.AddChild(button);
        row.AddChild(says);
        all.AddChild(row);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, 160f) };
        scroll.AddChild(list);
        all.AddChild(scroll);
        AddChild(all);
    }

    /// <summary>Checks the open scene and lists what it finds.</summary>
    public void Check()
    {
        foreach (var line in list.GetChildren()) line.QueueFree();
        if (SceneEdits.Root is not { } root) { says.Text = "There is no scene open."; return; }
        found = RuptureChecker.Check(root);
        says.Text = found.Count == 0 ? "Nothing found: everything Rupture looks for is set up to break." : $"{found.Count} found.";
        foreach (var one in found) list.AddChild(Line(one));
    }

    /// <summary>Puts right what can be put right with a click, all of it.</summary>
    /// <returns>How many it put right.</returns>
    public int FixAll()
    {
        int done = 0;
        foreach (var one in found) if (one.CanFix) { one.Fix(edits); done++; }
        Check();
        return done;
    }

    HBoxContainer Line(RuptureFinding one)
    {
        var line = new HBoxContainer();
        line.AddChild(new TextureRect { Texture = GetThemeIcon(one.Error ? "StatusError" : "StatusWarning", "EditorIcons"), StretchMode = TextureRect.StretchModeEnum.KeepCentered });
        line.AddChild(new Label { Text = one.Message, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (one.About != null) line.AddChild(Button("Select", "Selects the node this is about.", () => { if (IsInstanceValid(one.About)) SceneEdits.Choose(one.About); }));
        if (one.CanFix) line.AddChild(Button("Fix", "Puts this right now.", () => { one.Fix(edits); Check(); }));
        return line;
    }

    static Button Button(string text, string says, System.Action does)
    {
        var button = new Button { Text = text, TooltipText = says, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        button.Pressed += does;
        return button;
    }
}
#endif
