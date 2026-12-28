using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;

namespace Rupture.Showcase;

/// <summary>What was set in the panel, as lines to paste into a game.</summary>
static class OptionCode
{
    /// <summary>A line for each option that is not Rupture's own default.</summary>
    /// <param name="of">What they belong to.</param>
    /// <param name="sharp">In C#; else in GDScript.</param>
    internal static string Of(Subject of, bool sharp)
    {
        var own = of.Options.Where(one => one.IsOwn && one.Does).ToList();
        string node = new string(of.Title.Where(char.IsAsciiLetterOrDigit).ToArray());
        string mark = sharp ? "//" : "#";
        if (own.Count == 0) return $"{mark} {of.Title}: everything as Rupture sets it by itself.\n";
        var code = new StringBuilder($"{mark} {of.Title} ({of.Of.GetType().Name}): what is not Rupture's default.\n");
        if (sharp) node = char.ToLowerInvariant(node[0]) + node[1..];
        foreach (var one in own) code.Append(sharp ? Sharp(node, one) : $"${node}.{one.Name} = {Script(one)}\n");
        return code.ToString();
    }

    // (An option of a class of ours goes by its name in Godot; one that is the node's own is a property of it.)
    static string Sharp(string node, Option one) => char.IsUpper(one.Name[0]) ? $"{node}.{one.Name} = {Written(one, true)};\n" : $"{node}.Set(\"{one.Name}\", {Written(one, true)});\n";

    static string Script(Option one) => Written(one, false);

    static string Written(Option one, bool sharp)
    {
        var v = one.Value;
        switch (one.Kind)
        {
            case OptionKind.Switch: return v.AsBool() ? "true" : "false";
            case OptionKind.Number: return v.VariantType == Variant.Type.Int ? v.AsInt64().ToString(CultureInfo.InvariantCulture) : Real(v.AsDouble(), sharp);
            case OptionKind.Choice: return $"{v.AsInt32()}{(sharp ? " /* " + one.Read(v) + " */" : "")}";
            case OptionKind.Matter: return Loaded(v, nameof(RuptureMatter), "ownMatter", sharp);
            case OptionKind.Picture: return Loaded(v, nameof(Texture2D), "null", sharp);
            case OptionKind.Colour: return $"{(sharp ? "new " : "")}Color(\"{v.AsColor().ToHtml(v.AsColor().A < 1f)}\")";
            case OptionKind.Numbers: return $"{(sharp ? "new " : "")}{NameOf(v, sharp)}({string.Join(", ", Array.ConvertAll(Numbers.Of(v), n => Real(n, sharp)))})";
            default: return $"\"{v.AsString().CEscape()}\"";
        }
    }

    // (otherwise: what to write for one that is in no file.)
    static string Loaded(Variant v, string kind, string otherwise, bool sharp) =>
        v.AsGodotObject() is Resource { ResourcePath.Length: > 0 } one ? $"{(sharp ? $"GD.Load<{kind}>" : "load")}(\"{one.ResourcePath}\")" : otherwise;

    static string NameOf(Variant v, bool sharp) => v.VariantType switch
    {
        Variant.Type.Vector2 => "Vector2",
        Variant.Type.Rect2 => "Rect2",
        Variant.Type.Aabb => sharp ? "Aabb" : "AABB",
        _ => "Vector3",
    };

    static string Real(double v, bool sharp)
    {
        string text = ((float)v).ToString("0.######", CultureInfo.InvariantCulture);
        if (sharp) return text + "f";
        return text.Contains('.') ? text : text + ".0";
    }
}
