using System.Collections.Generic;
using System.Reflection;
using Godot;
using Rupture.Bench;

namespace Rupture;

/// <summary>
/// Measures what breaking costs on the computer it runs on. For each number in Counts it stands that many objects on a stage of its own,
/// breaks them all in the same frame, and reads the time of every frame that follows, the graphics card's time and how much is drawn. The
/// report is shown, printed and written to a file, with a table (.csv) beside it.
/// <para>Every run does the same work: the game's time moves one physics step each frame, so two runs differ only in how long the work took.
/// Each result carries a checksum of where the pieces ended to prove it, and is compared with the run before it.</para>
/// <para>Choose Benchmark in the Rupture menu, put one in an empty scene, or call <see cref="Run"/>. For numbers to rely on, measure in an exported game.</para>
/// </summary>
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureBench : Node3D
{
    /// <summary>Every run is done, and the report is written.</summary>
    /// <param name="report">The report.</param>
    [Signal] public delegate void FinishedEventHandler(string report);

    /// <summary>What is broken: a scene whose root is a RuptureObject or a baked RuptureBuilding. Empty: a block of concrete of 1 x 2 x 1 m, or with Buildings a tower of twelve storeys.</summary>
    [Export] public PackedScene Template { get; set; }

    /// <summary>Without a Template: brings towers down instead of breaking blocks.</summary>
    [Export] public bool Buildings { get; set; }

    /// <summary>How many objects are broken at once, one run for each number, in this order.</summary>
    [ExportGroup("Objects")]
    [Export] public int[] Counts { get; set; } = [1, 10, 25, 50, 100, 200];

    /// <summary>How many pieces the block breaks into. (A Template keeps its own number.)</summary>
    [Export(PropertyHint.Range, "2,1000")] public int Pieces { get; set; } = 30;

    /// <summary>The distance between two objects, m.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1,or_greater,suffix:m")] public float Spacing { get; set; } = 3f;

    /// <summary>How many buildings are brought down at once, in this order.</summary>
    [ExportGroup("Buildings")]
    [Export] public int[] BuildingCounts { get; set; } = [1, 4];

    /// <summary>How many more copies of the building stand beside them and stay up: what a street of buildings costs while only some of them fall.</summary>
    [Export(PropertyHint.Range, "0,20,1,or_greater")] public int StandBy { get; set; }

    /// <summary>How many bullet marks each building that falls gets before it is measured, spread over its sides: what marks cost. A scene keeps 500 at most, unless a RuptureBulletMarks in it says more.</summary>
    [Export(PropertyHint.Range, "0,2000,1,or_greater")] public int Marks { get; set; }

    /// <summary>How many balls of two tonnes strike the rubble of each building that fell, one every 0.4 s: what it costs to break it again (with the building's Rubble Breaks on). The rubble is then measured in place of the collapse: standing, it lies still, and after the break the balls come. 0: the collapse is measured.</summary>
    [Export(PropertyHint.Range, "0,15,1,or_greater")] public int Strikes { get; set; }

    /// <summary>The chunks the buildings crumble into, one run for each: X their size, Y how many, 1 being the usual.</summary>
    [Export] public Vector2[] Rubble { get; set; } = [new(1f, 0f), new(1f, 1f), new(0.5f, 1f), new(2.5f, 1f), new(4f, 1f), new(1f, 2f), new(1f, 4f)];

    /// <summary>Settings to give the buildings for this benchmark, or a RuptureLimits for the whole scene, by name: {"strain": true, "large_to_small": true}. What is not named stays as the building has it.</summary>
    [Export] public Godot.Collections.Dictionary With { get; set; } = [];

    /// <summary>How long what is measured stands, all cut, before it is broken, s: as in a level in which the player first has to walk up to it.</summary>
    [Export(PropertyHint.Range, "0,30,0.5,suffix:s")] public float Stood { get; set; }

    /// <summary>How long the frames are measured after each break, seconds of the game's time: one frame for each physics step in it. 0: five for objects, eight for buildings, which take three to come down.</summary>
    [ExportGroup("Measuring")]
    [Export(PropertyHint.Range, "0,30,0.5,suffix:s")] public float Seconds { get; set; }

    /// <summary>The larger numbers are skipped once a run's mean frame takes longer than this, ms. 0: every number is run.</summary>
    [Export(PropertyHint.Range, "0,1000,1,suffix:ms")] public float StopAbove { get; set; } = 200f;

    /// <summary>Whether the stage's light casts shadows: every loose piece is then drawn again into the shadow map.</summary>
    [Export] public bool Shadows { get; set; } = true;

    /// <summary>Begins as soon as the scene plays. Off: call <see cref="Begin"/>.</summary>
    [Export] public bool StartOnPlay { get; set; } = true;

    /// <summary>Closes the game when the report is written, for a run from a script. It ends with 1 if it was slower than the earlier run, else with 0.</summary>
    [Export] public bool QuitWhenDone { get; set; }

    /// <summary>The file the report is written to. Empty: rupture-benchmark.txt in the game's own folder (user://), or rupture-benchmark-buildings.txt.</summary>
    [ExportGroup("Report")]
    [Export(PropertyHint.GlobalSaveFile, "*.txt")] public string ReportFile { get; set; } = string.Empty;

    /// <summary>The .csv of an earlier run to compare with. Empty: the one this run is about to replace, if there is one.</summary>
    [Export(PropertyHint.GlobalFile, "*.csv")] public string CompareWith { get; set; } = string.Empty;

    /// <summary>A time counts as slower or faster than the earlier run's when it differs by more than this share of it.</summary>
    [Export(PropertyHint.Range, "0.01,1,0.01")] public float Tolerance { get; set; } = 0.1f;

    /// <summary>What each run measured, in the order they ran.</summary>
    public IReadOnlyList<RuptureBenchmarkResult> Results => results;

    /// <summary>The report. Empty until the runs are done.</summary>
    public string Report { get; private set; } = string.Empty;

    /// <summary>The comparison with the earlier run. Empty when there was none to compare with.</summary>
    public string Comparison { get; private set; } = string.Empty;

    /// <summary>Whether any time was slower than the earlier run's by more than Tolerance.</summary>
    public bool IsSlower { get; private set; }

    /// <summary>Whether it is measuring now.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>The file the report is written to.</summary>
    public string ReportPath => ProjectSettings.GlobalizePath(string.IsNullOrEmpty(ReportFile) ? $"user://rupture-benchmark{(OfBuildings ? "-buildings" : string.Empty)}.txt" : ReportFile);

    /// <summary>What each run measured, for GDScript: a dictionary for each, by the names of the columns of <see cref="RuptureBenchmarkResult"/> (mean_ms, worst_ms, checksum...).</summary>
    /// <returns>One for each run, in the order they ran.</returns>
    public Godot.Collections.Array<Godot.Collections.Dictionary> GetNumbers()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        foreach (var result in results)
        {
            var one = new Godot.Collections.Dictionary();
            foreach (var field in typeof(RuptureBenchmarkResult).GetFields(BindingFlags.Public | BindingFlags.Instance))
                one[Settings.NameOf(field.Name)] = field.GetValue(result) switch { int n => n, float f => f, uint sum => sum, var other => $"{other}" };
            all.Add(one);
        }

        return all;
    }

    /// <summary>Measures now, in a game that is playing.</summary>
    /// <param name="near">A node in the scene.</param>
    /// <param name="template">A scene whose root is a RuptureObject or a baked RuptureBuilding. Null: a block of concrete.</param>
    /// <returns>The benchmark, whose signal Finished tells when it is done. It stays under the root of the scene tree until you free it.</returns>
    public static RuptureBench Run(Node near, PackedScene template = null)
    {
        var bench = new RuptureBench { Name = "RuptureBench", Template = template };
        near.GetTree().Root.AddChild(bench);
        return bench;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessPriority = RuptureLoop.AfterItsFrame + 1;     // (after what follows Rupture's turn too: see BenchClock.Draw)
        if (GetTree().CurrentScene == this) BenchWords.Read(this, OS.GetCmdlineUserArgs());
        if (StartOnPlay) Begin();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        clock?.Draw(delta);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        // Stopped half way: the scene and the settings are left as they were found.
        if (IsRunning) Finish();
        stage?.Dispose();
        stage = null;
    }
}
