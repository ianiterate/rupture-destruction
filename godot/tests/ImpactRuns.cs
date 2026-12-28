#if TOOLS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;
using Rupture.Samples;

namespace Rupture.Tests;

/// <summary>
/// What the numbers in RuptureImpact.Costs.cs are fitted to: buildings of many sizes, brought down one, three and eight at a time. Run it in a
/// window on a machine that does nothing else: <c>godot --path . res://tests/impact_runs.tscn -- runs.csv</c>; tools/godot-impact-fit.py makes
/// the numbers of the table.
/// </summary>
public partial class ImpactRuns : Node
{
    // (Seconds of the game's time.)
    const float Falls = 8f;

    static readonly (string Name, Func<RuptureBuilding> Make)[] all =
    [
        ("house1", () => RuptureSamples.Building(1)),
        ("house3", () => RuptureSamples.Building(3)),
        ("house6", () => RuptureSamples.Building(6)),
        ("tower4", () => RuptureSamples.Tower(4)),
        ("tower8", () => RuptureSamples.Tower(8)),
        ("tower12", () => RuptureSamples.Tower(12)),
        ("tower20", () => RuptureSamples.Tower(20)),
        ("slim", () => RuptureSamples.Tower(12, 2, 2)),
        ("row7", () => RuptureSamples.Tower(7, 1, 1)),
        ("block", () => RuptureSamples.Tower(6, 6, 4)),
        ("fine", () => Cut(RuptureSamples.Tower(8), 60f, 150, null)),
        ("coarse", () => Cut(RuptureSamples.Tower(12), 900f, 48, null)),
        ("slabs", () => Cut(RuptureSamples.Tower(8), 220f, 48, FracturePattern.Slabs)),
        ("splinters", () => Cut(RuptureSamples.Tower(8), 220f, 48, FracturePattern.Splinters)),
        ("voxels", () => Cut(RuptureSamples.Tower(8), 220f, 48, FracturePattern.Voxels)),
    ];

    static RuptureBuilding Cut(RuptureBuilding one, float pieceMass, int maxPieces, FracturePattern? pattern)
    {
        one.PieceMass = pieceMass;
        one.MaxPieces = maxPieces;
        if (pattern is not { } how) return one;
        var matter = (RuptureMatter)(one.Matter ?? RuptureMatter.Preset("concrete")).Duplicate(true);
        matter.Set("pattern", (int)how);
        one.Matter = matter;
        return one;
    }

    // What the forecast was never fitted to, to see how far off it is. (Only when asked for by name.)
    static readonly (string Name, Func<RuptureBuilding> Make)[] unseen =
    [
        ("hexagons", () => Cut(RuptureSamples.Tower(8), 200f, 48, FracturePattern.Hexagon)),
        ("tets", () => Cut(RuptureSamples.Tower(16), 400f, 48, FracturePattern.Tets)),
        ("slabs120", () => Cut(RuptureSamples.Tower(6), 120f, 48, FracturePattern.Slabs)),
        ("brick", () => Cut(RuptureSamples.Building(4), 150f, 48, null)),
    ];

    /// <inheritdoc />
    public override void _Ready()
    {
        string[] words = OS.GetCmdlineUserArgs();
        _ = words.Contains("bodies") ? Limits(words[0]) : words.Contains("memory") ? Memory(words) : Run(words);
    }

    async Task Run(string[] words)
    {
        var text = new StringBuilder("name,elements,shapes,pieces,corners,stored,mass,bytes,bake_s,objects,standing_n,empty_ms,standing_ms,mean_ms,slow_ms,worst_ms,whole_mb,broken_mb,physics_ms,moving\n");
        var asked = words.Length < 2 ? all : all.Concat(unseen).Where(one => words[1].Split(',').Contains(one.Name)).ToArray();
        foreach (var (name, make) in asked)
        {
            var building = make();
            long from = Stopwatch.GetTimestamp();
            building.BakeParts();
            double baked = Stopwatch.GetElapsedTime(from).TotalSeconds;
            var size = Rupture.Editor.ImpactSize.OfBake(building.Structure.Read());
            string start = string.Create(CultureInfo.InvariantCulture, $"{name},{size.elements},{size.shapes},{size.pieces},{size.corners},{size.storedCorners},{size.mass},{Suite.SizeOnDisk(building.Structure)},{baked:0.00}");
            foreach (var (counts, others) in new (int[], int)[] { ([1, 3, 8], 0), ([1], 9) })
                foreach (var one in await Measured(BenchScene.Of(building), counts, others))
                    text.Append(start).Append(CultureInfo.InvariantCulture, $",{one.objects},{one.objects + others},0,{one.standingMs},{one.meanMs},{one.onePercentMs},{one.worstMs},{one.standingMb},{one.memoryMb},{one.physicsMs},{one.movingAtEnd}\n");
            building.Free();
            await System.IO.File.WriteAllTextAsync(words[0], text.ToString());
        }

        GetTree().Quit();
    }

    async Task<IReadOnlyList<RuptureBenchmarkResult>> Measured(PackedScene template, int[] counts, int others)
    {
        var bench = new RuptureBench { Template = template, BuildingCounts = counts, StandBy = others, Rubble = [new(1f, 1f)], Seconds = Falls, StopAbove = 0f, ReportFile = OS.GetUserDataDir().PathJoin("impact_run.txt") };
        AddChild(bench);
        while (bench.IsRunning) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var results = bench.Results.ToArray();
        bench.QueueFree();
        return results;
    }
}
#endif
