#if TOOLS
using System.IO;
using Godot;

namespace Rupture.EditorSide;

/// <summary>
/// The skills that tell an AI coding agent how to work with Rupture: which node fits a task, the calls to make, the rules that keep a break
/// working and how to check the result. They come with the addon as <c>SKILL.md</c> files; <see cref="Install"/> copies them to where an agent
/// such as Claude Code finds them.
/// </summary>
public static class RuptureSkills
{
    /// <summary>Where the skills are copied when no folder is given, from the project folder.</summary>
    public const string DefaultFolder = ".claude/skills";

    const string Source = "addons/rupture/skills";

    // What the skills were called until the Unity version's, which had the same names, got their own.
    static readonly string[] OldNames =
    [
        "rupture", "rupture-breakable-object", "rupture-buildings", "rupture-heat", "rupture-impact", "rupture-scene", "rupture-troubleshooting", "rupture-weapons",
    ];

    /// <summary>Copies the skills into the project, over an earlier copy of each. Other skills in the folder are left alone; only Rupture's own copies
    /// under the names they had before are taken away. Call it again after updating Rupture.</summary>
    /// <param name="folder">Where to put them, from the project folder or as a full path. Null: <see cref="DefaultFolder"/>.</param>
    /// <returns>How many skills were copied; 0 if the addon's own are gone.</returns>
    public static int Install(string folder = null)
    {
        string project = ProjectSettings.GlobalizePath("res:" + "//"), source = Path.Combine(project, Source);
        if (!Directory.Exists(source)) return 0;
        string target = Path.GetFullPath(Path.Combine(project, folder ?? DefaultFolder));
        int copied = 0;
        foreach (string skill in Directory.GetDirectories(source))
        {
            string text = Path.Combine(skill, "SKILL.md");
            if (!File.Exists(text)) continue;
            string to = Path.Combine(target, Path.GetFileName(skill));
            Directory.CreateDirectory(to);
            File.Copy(text, Path.Combine(to, "SKILL.md"), true);
            copied++;
        }

        if (copied > 0)
            foreach (string name in OldNames)
                RemoveOldCopy(Path.Combine(target, name), name);
        return copied;
    }

    // Only what Install put there itself: a real folder with nothing but Rupture's own SKILL.md for Godot in it.
    static void RemoveOldCopy(string folder, string name)
    {
        string file = Path.Combine(folder, "SKILL.md");
        if (!File.Exists(file) || (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) return;
        if (Directory.GetFileSystemEntries(folder).Length != 1) return;
        string[] lines = File.ReadAllLines(file);
        bool ours = lines.Length > 2 && lines[0] == "---" && lines[1] == "name: " + name && lines[2].StartsWith("description: ", System.StringComparison.Ordinal)
            && lines[2].Contains("Rupture") && lines[2].Contains("Godot");
        if (!ours) return;
        File.Delete(file);
        Directory.Delete(folder);
    }

    /// <summary>The same, said in the corner of the editor.</summary>
    internal static void InstallAndSay()
    {
        int copied = Install();
        if (copied == 0) SceneEdits.Complain($"The folder {Source} is not there, so no skills were installed.");
        else EditorInterface.Singleton.GetEditorToaster().PushToast($"{copied} skills for AI coding agents installed in {DefaultFolder} in the project folder.", EditorToaster.Severity.Info);
    }
}
#endif
