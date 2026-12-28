using System;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>One option of a thing: its name, what it does, what it may be, and what it is now.</summary>
sealed class Option
{
    /// <summary>What it belongs to.</summary>
    internal required Subject On { get; init; }

    /// <summary>Its name, as code has it.</summary>
    internal required string Name { get; init; }

    /// <summary>The heading it stands under.</summary>
    internal required string Heading { get; init; }

    /// <summary>How it is changed.</summary>
    internal required OptionKind Kind { get; init; }

    /// <summary>What it does, in a sentence or two.</summary>
    internal required string Says { get; init; }

    /// <summary>What Rupture sets it to by itself.</summary>
    internal required Variant Usual { get; init; }

    /// <summary>What the chapter began with, for each thing it is changed on.</summary>
    internal required Variant[] Starts { get; init; }

    /// <summary>The same for the first of them.</summary>
    internal Variant Start => Starts[0];

    /// <summary>For a number: from where to where its slider goes, and in what steps.</summary>
    internal Span Span { get; init; }

    /// <summary>For a number: what it is counted in, such as s or kg; empty for none.</summary>
    internal string Unit { get; init; } = "";

    /// <summary>For one of a list: the names and their numbers.</summary>
    internal (string name, int number)[] Choices { get; init; } = [];

    /// <summary>Whether it does something as the other options are now.</summary>
    internal bool Does { get; set; }

    /// <summary>Its name, as people read it.</summary>
    internal string Title => Name.Capitalize() is { Length: > 1 } words ? words[0] + words[1..].ToLowerInvariant() : Name;

    /// <summary>What it is now.</summary>
    internal Variant Value
    {
        get => On.Of.Get(Name);
        set => Change(value);
    }

    void Change(Variant value)
    {
        if (On.All.All(node => Same(value, node.Get(Name)))) return;
        Give(value);
        On.Tell(this);
    }

    /// <summary>Whether it is not as the chapter began.</summary>
    internal bool IsMoved => On.All.Where((node, i) => !Same(node.Get(Name), Starts[i])).Any();

    /// <summary>Whether it is not what Rupture sets it to by itself.</summary>
    internal bool IsOwn => !Same(Value, Usual);

    /// <summary>Sets it, and says so to nobody.</summary>
    /// <param name="value">What to.</param>
    internal void Give(Variant value) { foreach (var node in On.All) node.Set(Name, value); }

    /// <summary>The same with a value for each thing.</summary>
    internal void Give(Variant[] values) { for (int i = 0; i < values.Length; i++) On.All[i].Set(Name, values[i]); }

    /// <summary>Puts it back to what the chapter began with.</summary>
    internal void Reset()
    {
        Give(Starts);
        On.Tell(this);
    }

    static bool Same(Variant a, Variant b)
    {
        if (a.VariantType is Variant.Type.Float or Variant.Type.Int && b.VariantType is Variant.Type.Float or Variant.Type.Int)
            return Math.Abs(a.AsDouble() - b.AsDouble()) <= 1e-6 * Math.Max(1.0, Math.Abs(a.AsDouble()));
        return a.VariantType == Variant.Type.Object || b.VariantType == Variant.Type.Object ? a.AsGodotObject() == b.AsGodotObject() : a.Equals(b) || a.ToString() == b.ToString();
    }

    /// <summary>A value of it, as people read it.</summary>
    /// <param name="value">The value.</param>
    internal string Read(Variant value) => Kind switch
    {
        OptionKind.Switch => value.AsBool() ? "on" : "off",
        OptionKind.Number => Numbers.Read(value.AsDouble(), Unit),
        OptionKind.Choice => Array.Find(Choices, one => one.number == value.AsInt32()).name ?? value.ToString(),
        OptionKind.Matter => Matters.NameOf(value.AsGodotObject()),
        OptionKind.Picture => value.AsGodotObject() is Resource picture ? picture.ResourcePath.GetFile() : "none",
        OptionKind.Numbers => string.Join(", ", Array.ConvertAll(Numbers.Of(value), v => Numbers.Read(v))),
        OptionKind.Colour => "#" + value.AsColor().ToHtml(false),
        _ => value.AsString() is { Length: > 0 } text ? text : "none",
    };
}
