using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The options of what stands in the chapter, live. At first the few that change the most; "Advanced" unfolds every other one, under the
/// headings of the inspector, and a search. Each option says what it does, and what was set can be copied as code.
/// </summary>
public partial class OptionsPanel : PanelContainer
{
    const string Main = "", Here = "More for this chapter";
    const int FewTabs = 5;
    const float Below = -148f;      // where it ends above the foot of the screen

    readonly List<OptionRow> rows = new();
    readonly List<(Control head, Glyph fold, string name, List<OptionRow> under)> groups = new();
    readonly HashSet<string> closed = new();
    readonly Label title = Look.Say("", 34, Look.Cream, true), about = Look.Say("", 19, Look.Faint(0.6f)), none = Look.Say("No option of that name.", 20, Look.Faint(0.6f));
    readonly LineEdit search = new() { PlaceholderText = "Search an option", ClearButtonEnabled = false, CustomMinimumSize = new Vector2(0f, 40f) };
    readonly HFlowContainer tabs = new();
    readonly VBoxContainer list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    readonly ScrollContainer scroll = new() { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
    readonly Button copy = new() { Text = "Copy as code", SizeFlagsHorizontal = SizeFlags.ExpandFill }, reset = new() { Text = "Reset", SizeFlagsHorizontal = SizeFlags.ExpandFill }, tongue = new() { Text = "GD", TooltipText = "Copy as GDScript or as C#" };
    readonly OptionCard card = new();
    readonly AdvancedHead advanced = new();
    Subject now;
    IReadOnlyList<Subject> all = [];
    bool sharp;
    double copied;

    /// <summary>Whose options it shows now.</summary>
    internal Subject Now => now;

    /// <summary>Whether someone types in it: then keys are letters.</summary>
    internal bool IsTyping => GetViewport().GuiGetFocusOwner() is LineEdit;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 14, 24f, 18f));
        CustomMinimumSize = new Vector2(392f, 0f);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 10);
        AddChild(lines);
        var names = new VBoxContainer();
        names.AddThemeConstantOverride("separation", -4);
        names.AddChild(title);
        names.AddChild(about);
        lines.AddChild(names);
        tabs.AddThemeConstantOverride("h_separation", 6);
        tabs.AddThemeConstantOverride("v_separation", 6);
        lines.AddChild(tabs);
        var room = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        room.AddThemeConstantOverride("margin_right", 14);
        list.AddThemeConstantOverride("separation", 9);
        room.AddChild(list);
        scroll.AddChild(room);
        lines.AddChild(scroll);
        lines.AddChild(Foot());
        search.TextChanged += _ => Sift();
        advanced.Pressed += () => Unfold(!advanced.Open);
        // (A layer of its own: a container would lay it out with the rest.)
        var over = new Control { MouseFilter = MouseFilterEnum.Ignore, TopLevel = false };
        AddChild(over);
        over.AddChild(card);
    }

    HBoxContainer Foot()
    {
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 8);
        foreach (var button in new[] { copy, tongue, reset })
        {
            button.CustomMinimumSize = new Vector2(button == tongue ? 48f : 0f, 42f);
            button.AddThemeFontOverride("font", Look.Heavy);
            foot.AddChild(button);
        }

        copy.AddThemeStyleboxOverride("normal", Look.Box(Look.Orange, 8, 14f, 5f));
        copy.AddThemeStyleboxOverride("hover", Look.Box(Look.Orange.Lightened(0.1f), 8, 14f, 5f));
        copy.Pressed += Copy;
        reset.Pressed += Reset;
        tongue.Pressed += () => { sharp = !sharp; tongue.Text = sharp ? "C#" : "GD"; };
        return foot;
    }

    /// <summary>Shows the options of a chapter's things, the first one first.</summary>
    /// <param name="subjects">Those things.</param>
    internal void Show(IReadOnlyList<Subject> subjects)
    {
        all = subjects;
        foreach (var one in tabs.GetChildren())
        {
            tabs.RemoveChild(one);
            one.QueueFree();
        }

        tabs.Visible = subjects.Count > 1;
        var together = new ButtonGroup();
        if (subjects.Count > 1)
            foreach (var one in subjects)
            {
                var tab = new Button { Text = one.Title, ToggleMode = true, ButtonGroup = together, ButtonPressed = one == subjects[0] };
                tab.AddThemeFontSizeOverride("font_size", 19);
                tab.Pressed += () => Turn(one);
                tabs.AddChild(tab);
            }

        search.Text = "";
        Turn(subjects.Count > 0 ? subjects[0] : null);
    }

    void Turn(Subject to)
    {
        if (now != null) now.Changed -= Follow;
        now = to;
        Visible = to != null;
        card.Leave();
        foreach (var one in list.GetChildren())
        {
            list.RemoveChild(one);
            if (one != advanced && one != search && one != none) one.QueueFree();
        }

        rows.Clear();
        groups.Clear();
        if (to == null) return;
        to.Changed += Follow;
        title.Text = to.Title.ToUpperInvariant();
        var main = to.Main;
        var first = to.First.Select(to.Named).Where(one => one != null).Except(main).ToList();
        Group(Main, main);
        list.AddChild(advanced);
        list.AddChild(search);
        list.AddChild(none);
        if (first.Count > 0) Group(Here, first);
        foreach (var group in to.Options.Except(main).Except(first).GroupBy(one => one.Heading)) Group(group.Key, group);
        scroll.ScrollVertical = 0;
        Refresh();
    }

    void Group(string name, IEnumerable<Option> options)
    {
        string key = $"{now.Title}/{name}";
        // (Next to what the chapter is about, the rest waits closed.)
        if (name != Main && name != Here && now.First.Count > 0) closed.Add(key);
        var fold = new Glyph { Shows = Glyph.Sign.Fold, Open = !closed.Contains(key), MouseFilter = MouseFilterEnum.Ignore };
        var head = new Button { Flat = true, Alignment = HorizontalAlignment.Left, Text = name.ToUpperInvariant(), CustomMinimumSize = new Vector2(0f, 30f) };
        head.AddThemeFontOverride("font", Look.Heavy);
        head.AddThemeFontSizeOverride("font_size", 19);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) head.AddThemeColorOverride(state, state == "font_hover_color" ? Look.Orange.Lightened(0.25f) : Look.Orange);
        foreach (string state in new[] { "normal", "hover", "pressed" }) head.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        head.AddChild(fold);
        fold.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
        (fold.OffsetLeft, fold.OffsetRight, fold.OffsetTop, fold.OffsetBottom) = (-20f, 0f, -11f, 11f);
        head.Pressed += () => { if (!closed.Remove(key)) closed.Add(key); Sift(); };
        list.AddChild(head);
        var under = new List<OptionRow>();
        foreach (var one in options)
        {
            var row = OptionRow.For(one);
            row.Met += Meet;
            list.AddChild(row);
            rows.Add(row);
            under.Add(row);
        }

        groups.Add((head, fold, name, under));
    }

    void Meet(OptionRow row, bool came) { if (came) card.Tell(row); else card.Leave(); }

    void Follow(Option changed) => Refresh();

    /// <summary>Shows everything as it is now.</summary>
    internal void Refresh()
    {
        foreach (var row in rows) row.Refresh();
        int moved = now.Moved, others = now.Options.Count - now.Main.Count;
        about.Text = moved == 0 ? "Change them while it runs" : $"{moved} changed";
        advanced.Tell(others, now.Options.Except(now.Main).Count(one => one.IsMoved));
        reset.Disabled = moved == 0;
        Sift();
    }

    // Which rows are shown: those that do something now, under an open heading or with what is searched in their name or words.
    void Sift()
    {
        string sought = advanced.Open ? search.Text.Trim() : "";
        bool any = false;
        foreach (var (head, fold, name, under) in groups)
        {
            bool main = name == Main, seen = main || advanced.Open, open = seen && (main || sought.Length > 0 || !closed.Contains($"{now.Title}/{name}")), some = false;
            foreach (var row in under)
            {
                bool fits = row.Of.Does && (sought.Length == 0 || Has(row.Of, sought));
                some |= fits;
                row.Visible = fits && open;
            }

            head.Visible = some && seen && !main;
            any |= some;
            fold.Open = open;
            fold.QueueRedraw();
        }

        none.Visible = !any;
        Fit();
    }

    // With the main options alone it is only as tall as they are, and has the first things of many and the tool in hand, which is the last.
    void Fit()
    {
        bool open = advanced.Open;
        advanced.Visible = now.Options.Count > now.Main.Count;
        search.Visible = open;
        for (int i = 0; i < tabs.GetChildCount(); i++)
        {
            var tab = (Button)tabs.GetChild(i);
            tab.Visible = open || all.Count <= FewTabs || i < FewTabs - 2 || i == all.Count - 1 || all[i] == now;
        }

        scroll.VerticalScrollMode = open ? ScrollContainer.ScrollMode.Auto : ScrollContainer.ScrollMode.Disabled;
        (AnchorBottom, OffsetBottom) = open ? (1f, Below) : (0f, OffsetTop);
    }

    /// <summary>Shows the few main options, or all of them.</summary>
    /// <param name="all">Which.</param>
    internal void Unfold(bool all)
    {
        advanced.Open = all;
        card.Leave();
        Sift();
    }

    static bool Has(Option one, string sought) => one.Title.Contains(sought, StringComparison.OrdinalIgnoreCase) || one.Name.Contains(sought, StringComparison.OrdinalIgnoreCase)
        || (sought.Length > 3 && one.Says.Contains(sought, StringComparison.OrdinalIgnoreCase));

    void Copy()
    {
        DisplayServer.ClipboardSet(string.Join("\n", all.Select(one => OptionCode.Of(one, sharp))));
        copy.Text = "Copied";
        copied = 1.4;
    }

    void Reset()
    {
        now.Reset();
        Refresh();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (copied <= 0.0) return;
        copied -= Clock.Real(delta);
        if (copied <= 0.0) copy.Text = "Copy as code";
    }

    /// <summary>Turns to another of the chapter's things, for a film.</summary>
    /// <param name="which">Its place, from 0.</param>
    internal void Turn(int which)
    {
        var tab = (Button)tabs.GetChild(which);
        tab.ButtonPressed = true;
        tab.EmitSignal(BaseButton.SignalName.Pressed);
    }

    /// <summary>Types a word in the search, for a film.</summary>
    /// <param name="word">It.</param>
    internal void Search(string word)
    {
        search.Text = word;
        Unfold(true);
    }

    /// <summary>Points at an option, for a film.</summary>
    /// <param name="name">Its name.</param>
    internal void Point(string name)
    {
        if (rows.Find(row => row.Of.Name == name) is not { } row) return;
        if (!now.Main.Contains(row.Of)) Unfold(true);
        card.Tell(row);
    }
}
