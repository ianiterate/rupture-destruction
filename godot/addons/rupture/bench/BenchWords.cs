using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace Rupture.Bench;

/// <summary>
/// What a benchmark is told on the command line, after "--", when it is the scene that is run:
/// <c>godot --path . res://addons/rupture/bench/bench.tscn -- --buildings 1,4 --rubble 1:1 --seconds 8 --report out.txt --quit</c>.
/// </summary>
static class BenchWords
{
    /// <summary>Sets a benchmark by such words.</summary>
    /// <param name="bench">It.</param>
    /// <param name="words">The words, as they were given.</param>
    internal static void Read(RuptureBench bench, string[] words)
    {
        for (int i = 0; i < words.Length; i++)
        {
            string value = i + 1 < words.Length && !words[i + 1].StartsWith("--", StringComparison.Ordinal) ? words[i + 1] : null;
            Set(bench, words[i], value);
        }
    }

    static bool NeedsValue(string word) => word is "--template" or "--pieces" or "--stand-by" or "--marks" or "--strikes" or "--with" or "--stood" or "--rubble" or "--seconds" or "--report" or "--compare" or "--tolerance";

    static void Set(RuptureBench bench, string word, string value)
    {
        if (value == null && NeedsValue(word)) { GD.PushWarning($"Rupture benchmark: {word} needs a value after it, so it was left out."); return; }
        switch (word)
        {
            case "--objects": bench.Buildings = false; if (value != null) bench.Counts = Whole(value); break;
            case "--buildings": bench.Buildings = true; if (value != null) bench.BuildingCounts = Whole(value); break;
            case "--template": bench.Template = GD.Load<PackedScene>(value); break;
            case "--pieces": bench.Pieces = Whole(value)[0]; break;
            case "--stand-by": bench.StandBy = Whole(value)[0]; break;
            case "--marks": bench.Marks = Whole(value)[0]; break;
            case "--strikes": bench.Strikes = Whole(value)[0]; break;
            case "--with": bench.With = Settings(value); break;
            case "--stood": bench.Stood = Number(value); break;
            case "--rubble": bench.Rubble = value.Split(',').Select(one => one.Split(':')).Select(two => new Vector2(Number(two[0]), Number(two[^1]))).ToArray(); break;
            case "--seconds": bench.Seconds = Number(value); break;
            case "--no-shadows": bench.Shadows = false; break;
            case "--report": bench.ReportFile = value; break;
            case "--compare": bench.CompareWith = value; break;
            case "--tolerance": bench.Tolerance = Number(value); break;
            case "--quit": bench.QuitWhenDone = true; break;
        }
    }

    // "strain=true,safety=1.3" as names and values.
    static Godot.Collections.Dictionary Settings(string value)
    {
        var all = new Godot.Collections.Dictionary();
        foreach (string[] two in value.Split(',').Select(one => one.Split('='))) all[two[0]] = GD.StrToVar(two[^1]);
        return all;
    }

    static int[] Whole(string value) => value.Split(',').Select(one => int.Parse(one, CultureInfo.InvariantCulture)).ToArray();

    static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
