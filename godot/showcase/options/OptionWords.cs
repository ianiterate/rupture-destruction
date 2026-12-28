using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Godot;

namespace Rupture.Showcase;

/// <summary>What each option does, in the words of Rupture's own inspector, also in a build, where the source they are written in is gone.</summary>
internal static partial class OptionWords
{
    /// <summary>Holds them for the options that a node has as Godot's own exports. Written by WordsPage.</summary>
    internal const string Kept = "res://showcase/options/words.json";

    static Dictionary<string, string> kept;

    /// <summary>What an option does; null for one that nothing is said of.</summary>
    /// <param name="of">The node it belongs to.</param>
    /// <param name="name">Its name.</param>
    internal static string Of(GodotObject of, string name)
    {
        if ((of as RuptureNode)?.Describe(name) is { } says) return says;
        if (of is RuptureMatter && RuptureMatter.Describe(name) is { } about) return about;
        if (of.GetType().GetProperty(name)?.GetCustomAttribute<SaysAttribute>() is { } own) return own.Text;
        return (kept ??= Load()).GetValueOrDefault($"{of.GetType().Name}.{name}");
    }

    static Dictionary<string, string> Load()
    {
        var all = new Dictionary<string, string>();
        foreach (var (name, says) in Json.ParseString(FileAccess.GetFileAsString(Kept)).AsGodotDictionary<string, string>()) all[name] = says;
        return all;
    }

    /// <summary>What a number is counted in, read from what is said of it.</summary>
    /// <param name="says">That.</param>
    internal static string UnitIn(string says)
    {
        string first = says.Split(". ")[0];
        if (Share().IsMatch(first)) return "";
        if (Speed().IsMatch(first)) return "m/s";
        if (Turn().IsMatch(first)) return "°";
        if (Heat().IsMatch(first)) return "°C";
        if (Weight().IsMatch(first)) return Volume().IsMatch(first) ? "kg/m³" : "kg";
        if (Energy().IsMatch(first)) return Volume().IsMatch(first) ? "J/m³" : "J";
        if (Pressure().IsMatch(first)) return "Pa";
        if (Time().IsMatch(first)) return "s";
        return Length().IsMatch(first) ? "m" : "";
    }

    [GeneratedRegex(@"\bshare\b|how many times", RegexOptions.IgnoreCase)]
    private static partial Regex Share();

    [GeneratedRegex(@"\bm/s\b")]
    private static partial Regex Speed();

    [GeneratedRegex(@"\bdegrees\b(?! C)")]
    private static partial Regex Turn();

    [GeneratedRegex(@"°C|\bdegrees C|Celsius")]
    private static partial Regex Heat();

    [GeneratedRegex(@"(?:, |\()kg\b")]
    private static partial Regex Weight();

    [GeneratedRegex(@"(?:, |\()J\b")]
    private static partial Regex Energy();

    [GeneratedRegex(@"\b(?:kg|J)/m3")]
    private static partial Regex Volume();

    [GeneratedRegex(@", Pa\b")]
    private static partial Regex Pressure();

    [GeneratedRegex(@"\bseconds\b|(?:, |\()s\b")]
    private static partial Regex Time();

    [GeneratedRegex(@"(?:, |\()m\b(?!/)")]
    private static partial Regex Length();
}
