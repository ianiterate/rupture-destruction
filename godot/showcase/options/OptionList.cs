using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>Reads what can be changed about a node from the node itself, so an option that is added to Rupture is in the panel by itself.</summary>
static class OptionList
{
    // What is much of something that is usually nothing, or that says nothing of how much there can be.
    static readonly Dictionary<string, double> much = new()
    {
        ["seed"] = 100, ["Seed"] = 100, ["crack_width"] = 0.1, ["drop_smaller_than"] = 0.5, ["cell_size"] = 1, ["clusters"] = 20, ["snap_above"] = 50, ["range"] = 10, ["heaviest"] = 5000, ["load"] = 5000,
        ["max_loose_pieces"] = 1000, ["rubble_mass"] = 1000,
    };

    /// <summary>All options of a node, in the order of the inspector.</summary>
    /// <param name="on">What they are to belong to.</param>
    internal static List<Option> Of(Subject on)
    {
        var node = on.Of;
        var usual = (GodotObject)Activator.CreateInstance(node.GetType());
        var all = new List<Option>();
        string heading = "";
        foreach (var one in node.GetPropertyList())
        {
            var usage = (PropertyUsageFlags)one["usage"].AsInt64();
            if (usage.HasFlag(PropertyUsageFlags.Category)) heading = "";
            else if (usage.HasFlag(PropertyUsageFlags.Group)) heading = one["name"].AsString();
            else if (usage.HasFlag(PropertyUsageFlags.ScriptVariable) && Make(on, usual, one, heading) is { } made) all.Add(made);
        }

        if (usual is Node gone) gone.Free();
        return all;
    }

    static Option Make(Subject on, GodotObject usual, Godot.Collections.Dictionary one, string heading)
    {
        string name = one["name"].AsString();
        if (KindOf(one) is not { } kind || OptionWords.Of(on.Of, name) is not { } says) return null;
        Variant normal = usual.Get(name), now = on.Of.Get(name);
        if (kind == OptionKind.Picture && now.AsGodotObject() == null) return null;      // (there is none to choose here)
        string unit = kind == OptionKind.Number ? OptionWords.UnitIn(says) : "";
        return new Option
        {
            On = on,
            Name = name,
            Heading = heading.Length > 0 ? heading : "General",
            Kind = kind,
            Says = says,
            Usual = normal,
            Starts = on.All.Select(node => node.Get(name)).ToArray(),
            Unit = unit,
            Span = kind == OptionKind.Number ? SpanOf(one, much.TryGetValue(name, out double most) ? most / 4.0 : Math.Max(Math.Abs(normal.AsDouble()), Math.Abs(now.AsDouble())), unit) : default,
            Choices = kind == OptionKind.Choice ? ChoicesOf(one["hint_string"].AsString()) : [],
        };
    }

    static OptionKind? KindOf(Godot.Collections.Dictionary one)
    {
        var hint = (PropertyHint)one["hint"].AsInt64();
        switch ((Variant.Type)one["type"].AsInt64())
        {
            case Variant.Type.Bool: return OptionKind.Switch;
            case Variant.Type.Int when hint == PropertyHint.Enum: return OptionKind.Choice;
            case Variant.Type.Int when hint == PropertyHint.Layers3DPhysics: return null;     // (which layers a game has is the game's)
            case Variant.Type.Int or Variant.Type.Float: return OptionKind.Number;
            case Variant.Type.Vector2 or Variant.Type.Vector3 or Variant.Type.Aabb or Variant.Type.Rect2: return OptionKind.Numbers;
            case Variant.Type.Color: return OptionKind.Colour;
            case Variant.Type.String: return OptionKind.Text;
            case Variant.Type.Object when one["hint_string"].AsString() == nameof(RuptureMatter): return OptionKind.Matter;
            case Variant.Type.Object when one["hint_string"].AsString() == nameof(Texture2D): return OptionKind.Picture;
            default: return null;       // (meshes, scenes and baked files are chosen in the editor)
        }
    }

    // "Bottom Up:0,Top Down:1", or without the numbers.
    static (string, int)[] ChoicesOf(string says) => says.Split(',').Select((part, i) => part.Split(':') is [var name, var number] ? (name, int.Parse(number, CultureInfo.InvariantCulture)) : (part, i)).ToArray();

    static Span SpanOf(Godot.Collections.Dictionary one, double usual, string unit)
    {
        bool whole = (Variant.Type)one["type"].AsInt64() == Variant.Type.Int;
        if ((PropertyHint)one["hint"].AsInt64() != PropertyHint.Range) return Span.Open(0.0, usual, unit, whole);
        string[] parts = one["hint_string"].AsString().Split(',');
        double least = Number(parts[0]), most = Number(parts[1]);
        bool open = Array.IndexOf(parts, "or_greater") >= 0;
        if (open && most >= 1000.0) return Span.Open(least, usual, unit, whole);
        double step = parts.Length > 2 && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double given) ? given : 0.01;
        return new Span(least, most, whole ? Math.Max(1.0, step) : step, !open);
    }

    static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
