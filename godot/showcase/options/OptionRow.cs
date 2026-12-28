using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>One option in the panel: its name, what it is now, and what changes it.</summary>
public partial class OptionRow : VBoxContainer
{
    const int Text = 21;

    readonly HBoxContainer top = new();
    readonly Label title;
    readonly Glyph back = new() { Shows = Glyph.Sign.Back, TooltipText = "Put it back", FocusMode = FocusModeEnum.None };
    Action<Variant> show;
    bool showing;       // it is being told its value, which is not a change

    OptionRow(Option of)
    {
        Of = of;
        title = Look.Say(of.Title, Text, Look.Cream);
    }

    /// <summary>The mouse or the keyboard came to it, or left it.</summary>
    internal event Action<OptionRow, bool> Met;

    /// <summary>What it changes.</summary>
    internal Option Of { get; }

    /// <summary>Makes the row for an option.</summary>
    internal static OptionRow For(Option of)
    {
        var row = new OptionRow(of) { MouseFilter = MouseFilterEnum.Pass };
        row.Build();
        return row;
    }

    /// <summary>Shows what the option is now.</summary>
    internal void Refresh()
    {
        showing = true;
        show(Of.Value);
        showing = false;
        bool moved = Of.IsMoved;
        back.Visible = moved;
        title.AddThemeColorOverride("font_color", moved ? Look.Orange.Lightened(0.25f) : Look.Cream);
    }

    void Build()
    {
        AddThemeConstantOverride("separation", 0);
        top.AddThemeConstantOverride("separation", 6);
        top.MouseFilter = MouseFilterEnum.Pass;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(title);
        top.AddChild(back);
        AddChild(top);
        back.Pressed += Reset;
        show = Of.Kind switch
        {
            OptionKind.Switch => Switch(),
            OptionKind.Number => Number(),
            OptionKind.Choice => Choice(Array.ConvertAll(Of.Choices, one => one.name), v => Array.FindIndex(Of.Choices, one => one.number == v.AsInt32()), i => Of.Choices[i].number),
            OptionKind.Matter => Matter(),
            OptionKind.Picture => Picture(),
            OptionKind.Numbers => Several(),
            OptionKind.Colour => Colour(),
            _ => Word(),
        };
        MouseEntered += () => Met?.Invoke(this, true);
        MouseExited += () => { if (!GetGlobalRect().HasPoint(GetGlobalMousePosition())) Met?.Invoke(this, false); };
    }

    void Give(Variant value)
    {
        if (showing) return;
        Of.Value = value;
        Refresh();
    }

    void Reset()
    {
        Of.Reset();
        Refresh();
    }

    // What changes it goes to the right of the name, or below it.
    T Put<T>(T one, bool below = false)
        where T : Control
    {
        (below ? (Container)this : top).AddChild(one);
        one.FocusEntered += () => Met?.Invoke(this, true);
        one.MouseEntered += () => Met?.Invoke(this, true);
        return one;
    }

    Action<Variant> Switch()
    {
        var toggle = Put(new Toggle());
        toggle.Toggled += on => Give(on);
        return v => toggle.ButtonPressed = v.AsBool();
    }

    Action<Variant> Number()
    {
        bool whole = Of.Start.VariantType == Variant.Type.Int;
        var span = Of.Span;
        var field = Put(NumberField.Of(v => Of.Read(v)));
        var track = Put(new Track { MinValue = span.Least, MaxValue = Math.Max(span.Most, Of.Start.AsDouble()), Step = span.Step, Mark = Of.Start.AsDouble() }, true);
        Variant Made(double v) => whole ? (int)Math.Round(v) : (float)v;
        track.ValueChanged += v => Give(Made(v));
        field.Typed += v => Give(Made(span.Closed ? Math.Clamp(v, span.Least, span.Most) : Math.Max(v, span.Least)));
        return v =>
        {
            // (Typed past its end, the slider grows with it.)
            if (v.AsDouble() > track.MaxValue) track.MaxValue = v.AsDouble();
            track.Value = v.AsDouble();
            field.Show(v.AsDouble());
        };
    }

    Action<Variant> Choice(string[] names, Func<Variant, int> find, Func<int, Variant> pick)
    {
        var list = Put(new OptionButton { CustomMinimumSize = new Vector2(150f, 34f), Alignment = HorizontalAlignment.Left, FitToLongestItem = false });
        foreach (string name in names) list.AddItem(name);
        list.ItemSelected += i => Give(pick((int)i));
        return v => list.Selected = find(v);
    }

    // The five that come with Rupture, and the thing's own if it began with one.
    Action<Variant> Matter()
    {
        string began = Matters.NameOf(Of.Start.AsGodotObject());
        string[] names = Array.IndexOf(Matters.Names, began) < 0 ? [.. Matters.Names, began] : Matters.Names;
        return Choice(names, v => Array.IndexOf(names, Matters.NameOf(v.AsGodotObject())), i => i < Matters.Names.Length ? Matters.Named(names[i]) : Of.Start);
    }

    Action<Variant> Picture()
    {
        var toggle = Put(new Toggle());
        toggle.Toggled += on => Give(on ? Of.Start : default);
        return v => toggle.ButtonPressed = v.AsGodotObject() != null;
    }

    Action<Variant> Several()
    {
        var line = new GridContainer { Columns = 3 };
        line.AddThemeConstantOverride("h_separation", 6);
        line.AddThemeConstantOverride("v_separation", 4);
        int count = Numbers.Of(Of.Start).Length;
        if (count is 2 or 4) line.Columns = 2;
        var fields = new NumberField[count];
        AddChild(line);
        for (int i = 0; i < count; i++)
        {
            int which = i;
            var field = fields[i] = NumberField.Of(Numbers.Read);
            field.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            field.FocusEntered += () => Met?.Invoke(this, true);
            field.Typed += typed =>
            {
                var all = Numbers.Of(Of.Value);
                all[which] = typed;
                Give(Numbers.Join(all, Of.Start));
            };
            line.AddChild(field);
        }

        return v =>
        {
            var all = Numbers.Of(v);
            for (int i = 0; i < count; i++) fields[i].Show(all[i]);
        };
    }

    Action<Variant> Colour()
    {
        var pick = Put(new ColorPickerButton { CustomMinimumSize = new Vector2(84f, 30f) });
        pick.ColorChanged += c => Give(c);
        return v => pick.Color = v.AsColor();
    }

    Action<Variant> Word()
    {
        var field = Put(new LineEdit { CustomMinimumSize = new Vector2(150f, 0f), PlaceholderText = "none" });
        field.TextSubmitted += text => { Give(text); field.ReleaseFocus(); };
        field.FocusExited += () => Give(field.Text);
        return v => field.Text = v.AsString();
    }
}
