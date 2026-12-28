#if TOOLS
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Godot;

namespace Rupture.EditorSide;

/// <summary>What the settings that a node or resource of ours has as Godot's own exports are for, read from where they are written: the addon comes with its source.</summary>
internal static partial class SourceWords
{
    static readonly Dictionary<Type, Dictionary<string, string>> known = new();

    /// <summary>What a setting does; null if it is not one of ours.</summary>
    /// <param name="of">The node or resource.</param>
    /// <param name="setting">The setting's name.</param>
    internal static string Of(GodotObject of, string setting)
    {
        for (var type = of.GetType(); type?.Namespace == nameof(Rupture); type = type.BaseType)
        {
            if (!known.TryGetValue(type, out var words)) known[type] = words = Read(type);
            if (words.TryGetValue(setting, out string says)) return says;
        }

        return null;
    }

    /// <summary>Whether something is one of our nodes or resources.</summary>
    /// <param name="one">What is shown in the inspector.</param>
    internal static bool IsOurs(GodotObject one) => one is Node or Resource && one.GetType().Namespace == nameof(Rupture);

    static Dictionary<string, string> Read(Type type)
    {
        var words = new Dictionary<string, string>();
        if (type.GetCustomAttribute<ScriptPathAttribute>(false) is not { } where) return words;
        foreach (string source in Sources(where.Path))
            foreach (Match one in Exported().Matches(source)) words[one.Groups["name"].Value] = Tags().Replace(Lines().Replace(one.Groups["says"].Value, " "), m => Spaced(m.Groups["to"].Value)).Trim();
        return words;
    }

    // (A node may be written in several files: RuptureObject.cs, RuptureObject.Prepared.cs.)
    static IEnumerable<string> Sources(string path)
    {
        string folder = path.GetBaseDir(), start = path.GetFile().Split('.')[0] + ".";
        foreach (string file in DirAccess.GetFilesAt(folder))
            if (file.StartsWith(start, StringComparison.Ordinal) && file.EndsWith(".cs", StringComparison.Ordinal)) yield return Godot.FileAccess.GetFileAsString(folder.PathJoin(file));
    }

    // (A name that is pointed at, as the inspector writes it.)
    static string Spaced(string name) => name[(name.LastIndexOf('.') + 1)..].Capitalize();

    [GeneratedRegex(@"/// <summary>(?<says>(?:(?!</summary>).)*)</summary>\s*(?:\[ExportGroup[^\n]*\n\s*)?\[Export[^\n]*?\]\s+public [^\n{=]*? (?<name>\w+)(?: \{|\s*\n)", RegexOptions.Singleline)]
    private static partial Regex Exported();

    [GeneratedRegex(@"\s*\n\s*/// ?")]
    private static partial Regex Lines();

    [GeneratedRegex(@"<(?:see|paramref) (?:cref|name)=""(?<to>[^""]*)"" ?/>|</?c>")]
    private static partial Regex Tags();
}
#endif
