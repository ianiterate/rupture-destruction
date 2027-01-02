using System;
using System.Globalization;
using System.Linq;
using Rupture;
using Rupture.Baked;
using UnityEngine;

/// <summary>The program of tools/bench.sh: runs Rupture's own benchmark as its command line says (-objects 10,100, or -buildings 1,4, or -walls 1,10 with -balls 15 or -stood 2, each with -template mill for another scene; with -marks 500, -strikes 15, -standby 9 and -with strain=True,safety=1.5; and -report file), and quits.</summary>
public sealed class BenchPlayer : MonoBehaviour
{
    [SerializeField] BakedBuilding building, breaksAgain;

    /// <summary>What is brought down with -buildings.</summary>
    public BakedBuilding Building { set => building = value; }

    /// <summary>The same, baked with Rubble Breaks on: what is brought down with -strikes.</summary>
    public BakedBuilding BreaksAgain { set => breaksAgain = value; }

    void Start()
    {
        string objects = Given("-objects"), buildings = Given("-buildings");
        int strikes = int.Parse(Given("-strikes") ?? "0", CultureInfo.InvariantCulture);
        if (strikes > 0) building = breaksAgain;
        var template = Given("-template") is { } scene ? GetComponent<BenchScenes>().Of(scene) : null;
        if (template && buildings != null) building = template.GetComponent<BakedBuilding>();
        MonoBehaviour changed = template ? template.GetComponent<BakedBuilding>() : building;
        if (!changed) changed = template.GetComponent<BreakableObject>();
        // (The building is a prefab of the program: what is set here holds until it ends.)
        foreach (string one in (Given("-with") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] both = one.Split('=');
            // (One of the whole scene is the manager's.)
            object its = changed && changed.GetType().GetField(both[0]) != null ? changed : (TryGetComponent<RuptureManager>(out var manager) ? manager : gameObject.AddComponent<RuptureManager>());
            var field = its.GetType().GetField(both[0]);
            field.SetValue(its, Convert.ChangeType(both[1], field.FieldType, CultureInfo.InvariantCulture));
        }

        if (Given("-walls") is { } walls)
        {
            var stage = gameObject.AddComponent<BenchWalls>();
            stage.Stood = float.Parse(Given("-stood") ?? "0", CultureInfo.InvariantCulture);
            stage.Traced = Given("-traced") != null;
            stage.Run(template, Whole(walls), int.Parse(Given("-balls") ?? "0", CultureInfo.InvariantCulture), Given("-report"));
            return;
        }

        var bench = buildings == null ? RuptureBenchmark.Run(template ? template.GetComponent<BreakableObject>() : null) : RuptureBenchmark.Run(building);
        // (It begins in its own Start, a frame from now.)
        if (objects != null) bench.counts = Whole(objects);
        if (buildings != null) bench.buildingCounts = Whole(buildings);
        bench.spacing = template ? 6f : bench.spacing;
        bench.marks = int.Parse(Given("-marks") ?? "0", CultureInfo.InvariantCulture);
        bench.strikes = strikes;
        bench.standBy = int.Parse(Given("-standby") ?? "0", CultureInfo.InvariantCulture);
        bench.rubble = new[] { new BenchmarkRubble(1f, 1f) };
        bench.reportFile = Given("-report");
        bench.quitWhenDone = true;
    }

    static int[] Whole(string value) => value.Split(',').Select(one => int.Parse(one, CultureInfo.InvariantCulture)).ToArray();

    static string Given(string word)
    {
        // (In a browser the page's address says it: ?-template wall&-walls 1,4)
        string[] all = Application.platform == RuntimePlatform.WebGLPlayer
            ? Uri.UnescapeDataString(Application.absoluteURL[(Application.absoluteURL.IndexOf('?') + 1)..]).Split('&', ' ') : Environment.GetCommandLineArgs();
        int at = Array.IndexOf(all, word);
        return at >= 0 && at + 1 < all.Length ? all[at + 1] : null;
    }
}
