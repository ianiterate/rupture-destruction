#if TOOLS
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.EditorSide;

/// <summary>
/// What the editor's buttons do, from a command line: for a build script, and for an AI agent, which cannot click.
/// <code>godot --headless --path . res://addons/rupture/command/command.tscn -- bake res://level.tscn</code>
/// Without words after the "--" it says what it can do. It quits with 0 if all went well.
/// </summary>
public partial class RuptureCommand : Node
{
    const string Usage = """
        bake SCENE [NODE]            Bakes the scene's buildings, or only that one, and saves the scene.
        cut SCENE [NODE]             Saves the cut of its RuptureObjects, or only of that one, and saves the scene.
        check SCENE                  Says what will not break as it is meant to. Quits with 1 if something cannot work.
        forecast SCENE NODE [k=v]    What a building costs the game. k=v: copies=10 falling=3 piece_mass=100 pattern=slabs target_fps=60 game_ms=9 ...
        skills [FOLDER]              Installs the skills for AI agents (.claude/skills in the project).
        """;

    /// <inheritdoc />
    public override void _Ready() => GetTree().Quit(Do(OS.GetCmdlineUserArgs()) ? 0 : 1);

    /// <summary>Does what is asked.</summary>
    /// <param name="words">The words after the "--".</param>
    /// <returns>Whether all went well.</returns>
    internal static bool Do(IReadOnlyList<string> words)
    {
        string more = words.Count > 2 ? words[2] : null;
        switch (words.Count > 0 ? words[0] : "")
        {
            case "bake" when words.Count > 1: return Change<RuptureBuilding>(words[1], more, Bake);
            case "cut" when words.Count > 1: return Change<RuptureObject>(words[1], more, Cut);
            case "check" when words.Count > 1: return Look(words[1], Check);
            case "forecast" when more != null: return Look(words[1], root => Forecast(root, more, words.Skip(3)));
            case "skills":
                int copied = RuptureSkills.Install(words.Count > 1 ? words[1] : null);
                GD.Print($"{copied} skills installed.");
                return copied > 0;
            default:
                GD.Print(Usage);
                return false;
        }
    }

    // Opens a scene without playing it: nothing of it enters the tree.
    static bool Look(string scene, Func<Node, bool> what)
    {
        if (!ResourceLoader.Exists(scene) || GD.Load(scene) is not PackedScene packed) { GD.PrintErr($"There is no scene {scene}."); return false; }
        var root = packed.Instantiate(PackedScene.GenEditState.Main);
        try { return what(root); }
        finally { root.Free(); }
    }

    static bool Change<T>(string scene, string only, Func<T, bool> change)
        where T : Node => Look(scene, root =>
        {
            var all = All<T>(root).Where(one => only == null || one.Name == only).ToList();
            if (all.Count == 0) { GD.PrintErr($"{scene} has no {typeof(T).Name}{(only == null ? "" : $" named {only}")}."); return false; }
            bool well = true;
            foreach (var one in all) well &= change(one);
            var made = new PackedScene();
            return made.Pack(root) == Error.Ok && ResourceSaver.Save(made, scene) == Error.Ok && well;
        });

    static IEnumerable<T> All<T>(Node under)
        where T : Node
    {
        if (under is T one) yield return one;
        foreach (var child in under.GetChildren()) foreach (var found in All<T>(child)) yield return found;
    }

    static bool Bake(RuptureBuilding building)
    {
        try
        {
            SavedBeside.KeepBake(building);
            GD.Print($"{building.Name}: {building.Structure.Summary}");
            return true;
        }
        catch (InvalidOperationException e) { GD.PrintErr($"{building.Name}: {e.Message}"); return false; }
    }

    static bool Cut(RuptureObject one)
    {
        int pieces = one.SaveCut();
        if (pieces > 0) SavedBeside.KeepCut(one);
        GD.Print($"{one.Name}: {pieces} pieces");
        return pieces > 0;
    }

    static bool Check(Node root)
    {
        var found = RuptureChecker.Check(root);
        foreach (var one in found) GD.Print($"{(one.Error ? "ERROR" : "note ")} {(one.About == null ? "the scene" : root.GetPathTo(one.About))}: {one.Message}");
        if (found.Count == 0) GD.Print("Nothing found: all of it can break as it is meant to.");
        return !found.Any(one => one.Error);
    }

    static bool Forecast(Node root, string name, IEnumerable<string> words)
    {
        if (All<RuptureBuilding>(root).FirstOrDefault(one => one.Name == name) is not { } building) { GD.PrintErr($"There is no RuptureBuilding named {name}."); return false; }
        var plan = new Godot.Collections.Dictionary();
        foreach (string word in words)
        {
            string[] both = word.Split('=', 2);
            if (both.Length == 2) plan[both[0]] = both[1].IsValidFloat() ? both[1].ToFloat() : both[1];
        }

        var report = building.ForecastImpact(plan);
        if (report.Count > 0) GD.Print(report["summary"]);
        return report.Count > 0;
    }
}
#endif
