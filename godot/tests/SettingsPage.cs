#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Godot;
using Rupture.EditorSide;

namespace Rupture.Tests;

/// <summary>Writes docs/settings.md from the nodes themselves: every setting, its default and what it does. Run the scene tests/settings_page.tscn after changing one.</summary>
public partial class SettingsPage : Node
{
    /// <summary>Where it goes.</summary>
    public const string At = "res://docs/settings.md";

    /// <inheritdoc />
    public override void _Ready()
    {
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(At), Text());
        GetTree().Quit();
    }

    /// <summary>The page as it should be now.</summary>
    /// <returns>Markdown.</returns>
    public static string Text()
    {
        var page = new StringBuilder("# Settings\n\nWritten by `tests/settings_page.tscn` from the nodes themselves. In the inspector each says the same as its tooltip.\nIn GDScript they are properties by these names: `$House.ragged_break = 0.4`, `$House.PieceMass = 120.0`.\n");
        Heading(page, "Things that break");
        foreach (var one in new Node[] { new RuptureBuilding(), new RuptureElement(), new RuptureObject(), new RuptureLayers(), new RuptureMeltable(), new RuptureDentable(), new RuptureDecoration() }) Take(page, one);
        Heading(page, "What breaks them");
        foreach (var one in new Node[] { new RuptureStriker(), new RuptureCharge(), new RuptureSaw(), new RuptureCarver(), new RuptureTouch(), new RuptureFlame(), new RuptureWindBox(), new RuptureTwister(), new RuptureZone() }) Take(page, one);
        Heading(page, "For the scene");
        foreach (var one in new Node[] { new RuptureFoundationBox(), new RuptureDustCloud(), new RuptureSounds(), new RuptureSmallDebris(), new RuptureBulletMarks(), new RuptureReplay(), new RuptureLimits() }) Take(page, one);
        Heading(page, "Resources");
        page.Append("\nConcrete, brick, glass, timber and steel are in `addons/rupture/matter/`; copy one to make your own matter.\n");
        Table(page, new RuptureMatter(), RuptureMatter.Describe);
        Table(page, new RuptureBricks(), _ => null);
        Table(page, new RuptureWallLayer(), _ => null);
        return page.ToString();
    }

    static void Heading(StringBuilder page, string text) => page.Append(CultureInfo.InvariantCulture, $"\n# {text}\n");

    static void Take(StringBuilder page, Node one)
    {
        Table(page, one, one is RuptureNode node ? node.Describe : _ => null);
        one.Free();
    }

    static void Table(StringBuilder page, GodotObject of, Func<string, string> says)
    {
        page.Append(CultureInfo.InvariantCulture, $"\n## {of.GetType().Name}\n");
        var under = new List<(string Heading, StringBuilder Lines)> { ("", new StringBuilder()) };
        int now = 0;
        foreach (var one in of.GetPropertyList())
        {
            string setting = one["name"].AsString();
            var usage = (PropertyUsageFlags)one["usage"].AsInt32();
            // (What a node has of the node it derives from comes with a category of its own, under no heading.)
            if (usage.HasFlag(PropertyUsageFlags.Category)) { now = 0; continue; }
            if (usage.HasFlag(PropertyUsageFlags.Group)) { under.Add((setting, new StringBuilder())); now = under.Count - 1; continue; }
            if (!usage.HasFlag(PropertyUsageFlags.ScriptVariable) || (says(setting) ?? SourceWords.Of(of, setting)) is not { } does) continue;
            under[now].Lines.Append(CultureInfo.InvariantCulture, $"| `{setting}` | {Value(of.Get(setting), one)} | {does.Replace("|", "\\|").Replace("\n", " ")} |\n");
        }

        foreach (var (heading, lines) in under)
        {
            if (lines.Length == 0) continue;
            if (heading.Length > 0) page.Append(CultureInfo.InvariantCulture, $"\n### {heading}\n");
            page.Append("\n| Setting | Default | What it does |\n| --- | --- | --- |\n").Append(lines);
        }
    }

    static string Value(Variant v, Godot.Collections.Dictionary one)
    {
        if (v.VariantType == Variant.Type.Bool) return v.AsBool() ? "on" : "off";
        if (one["hint"].AsInt32() == (int)PropertyHint.Enum && v.VariantType == Variant.Type.Int)
        {
            string[] names = one["hint_string"].AsString().Split(',');
            foreach (string name in names) if (name.EndsWith(":" + v.AsInt32(), StringComparison.Ordinal)) return name.Split(':')[0];
            return names[v.AsInt32()];
        }

        return v.VariantType switch
        {
            Variant.Type.Int when one["hint"].AsInt32() == (int)PropertyHint.Layers3DPhysics => v.AsUInt32() switch { uint.MaxValue => "all layers", 0 => "no layer", var some => $"{some}" },
            Variant.Type.Nil or Variant.Type.Object => "empty",
            Variant.Type.Float => v.AsSingle().ToString("0.####", CultureInfo.InvariantCulture),
            Variant.Type.Vector3 => v.AsVector3().ToString("0.##"),
            Variant.Type.Array => "none",
            _ => v.ToString(),
        };
    }
}
#endif
