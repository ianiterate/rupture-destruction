using System.IO;
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>The benchmark: it measures and reports, and two runs do the same work.</content>
public partial class Suite
{
    static string BenchFile => OwnFile("rupture-benchmark-test.txt");

    RuptureBench Bench(PackedScene of, params int[] counts) => Bench(of, 0, [], counts);

    RuptureBench Bench(PackedScene of, int marks, Godot.Collections.Dictionary with, int[] counts, int strikes = 0)
    {
        var bench = new RuptureBench { Marks = marks, Strikes = strikes, With = with, Name = "Bench", Template = of, Counts = counts, BuildingCounts = counts, Rubble = [new(1f, 1f)], Pieces = 12, Seconds = 1f, ReportFile = BenchFile };
        AddChild(bench);
        return bench;
    }

    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task<RuptureBench> Measured(RuptureBench bench)
    {
        for (double until = Godot.Time.GetTicksMsec() + 60000.0; bench.IsRunning && Godot.Time.GetTicksMsec() < until;) await Frames(1);
        Check(!bench.IsRunning && bench.Report.Length > 0, "the benchmark ends, with a report");
        return bench;
    }

    /// <summary>Every number is measured, the report is written, and the game's settings are as they were.</summary>
    [Test]
    public async Task BenchmarkMeasuresAndPutsAllBack()
    {
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
        var (steps, scale, most) = (Engine.PhysicsTicksPerSecond, Engine.TimeScale, Engine.MaxPhysicsStepsPerFrame);
        var bench = Bench(null, 2, 5);
        Check(bench.IsRunning && Engine.PhysicsTicksPerSecond != steps, "it starts by itself");
        await Measured(bench);
        Check(bench.Results.Count == 2 && bench.Results[0].objects == 2 && bench.Results[1].objects == 5, "a result for each number");
        foreach (var one in bench.Results)
        {
            Check(one.pieces >= one.objects * 6, $"every block broke: {one.pieces} pieces of {one.objects}");
            Check(one.meanMs > 0f && one.worstMs >= one.medianMs && one.breakMs > 0f, $"its frames were read: {one.meanMs}, {one.worstMs}, {one.breakMs} ms");
        }

        Check(bench.GetNumbers()[1]["objects"].AsInt32() == 5, "GDScript reads the same numbers");
        Check(bench.Comparison.Length == 0, "there was no earlier run to compare with");
        Check((await File.ReadAllLinesAsync(Path.ChangeExtension(BenchFile, ".csv"))).Length == 3, "a heading and a line for each run in the table");
        // (What breaks brings the scene's manager, which has its own say in how many steps a frame may take.)
        if (Engine.MaxPhysicsStepsPerFrame == RuptureManager.Instance.maxStepsPerFrame) most = Engine.MaxPhysicsStepsPerFrame;
        Check(Engine.PhysicsTicksPerSecond == steps && Mathf.IsEqualApprox(Engine.TimeScale, scale) && Engine.MaxPhysicsStepsPerFrame == most && RenderingServer.RenderLoopEnabled, $"the game's own settings are back: {Engine.PhysicsTicksPerSecond} steps, not {steps}; time {Engine.TimeScale}, not {scale}; at most {Engine.MaxPhysicsStepsPerFrame}, not {most}; drawing {RenderingServer.RenderLoopEnabled}");
        await Frames(2);
        Check(RuptureManager.LoosePieces == 0, $"no piece is left: {RuptureManager.LoosePieces}");
        bench.Free();
    }

    /// <summary>A second benchmark in the same game does the same work, and is compared with the first.</summary>
    [Test]
    public async Task BenchmarkDoesTheSameWorkTwice()
    {
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
        uint first = 0;
        for (int run = 0; run < 2; run++)
        {
            var bench = await Measured(Bench(null, 6));
            uint sum = bench.Results[0].checksum;
            if (run == 0) first = sum;
            else Check(sum == first && bench.Comparison.Contains("  yes") && !bench.Comparison.Contains("  NO"), $"the pieces end where they did: {first:x8}, {sum:x8}\n{bench.Comparison}");
            bench.Free();
        }
    }

    /// <summary>Bullet marks change nothing of a fall and leave with the building; settings are given to the copies alone.</summary>
    [Test]
    public async Task BenchmarkMarksAndSetsItsBuildings()
    {
        var house = RuptureSamples.Building();
        house.Structure = house.BakeParts();
        var copied = BenchScene.Of(house);
        house.Free();
        var sums = new uint[3];
        for (int run = 0; run < 3; run++)
        {
            File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
            var bench = Bench(copied, run == 1 ? 40 : 0, run == 2 ? new() { ["strain"] = true, ["safety"] = 1.05f } : [], [1]);
            int most = 0;
            for (double until = Godot.Time.GetTicksMsec() + 60000.0; bench.IsRunning && Godot.Time.GetTicksMsec() < until;)
            {
                most = Mathf.Max(most, RuptureMarks.Count);
                await Frames(1);
            }

            await Measured(bench);
            sums[run] = bench.Results[0].checksum;
            Check(run == 1 ? most > 10 : most == 0, $"marks only where they are asked for: {most}");
            Check(bench.Report.Contains("40 bullet marks") == (run == 1) && bench.Report.Contains("strain") == (run == 2), $"the report says what was asked:\n{bench.Report}");
            bench.Free();
            Check(RuptureMarks.Count == 0, $"they left with the building: {RuptureMarks.Count}");
        }

        Check(sums[0] == sums[1], $"every piece ends where it did without marks: {sums[0]:x8}, {sums[1]:x8}");
        File.Delete(BenchFile);
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
    }

    /// <summary>The rubble of a building that fell is struck by balls and measured, in place of the fall. (Two such runs are compared by tools/bench.sh.)</summary>
    [Test]
    public async Task BenchmarkStrikesTheRubble()
    {
        var house = RuptureSamples.Building();
        house.Set("rubble_breaks", true);
        house.Structure = house.BakeParts();
        var copied = BenchScene.Of(house);
        house.Free();
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
        var bench = Bench(copied, 0, [], [1], 3);
        int balls = 0;
        for (double until = Godot.Time.GetTicksMsec() + 60000.0; bench.IsRunning && Godot.Time.GetTicksMsec() < until;)
        {
            balls = Mathf.Max(balls, UnityEngine.Object.FindObjectsByType<RuptureProjectile>().Length);
            await Frames(1);
        }

        await Measured(bench);
        Check(balls > 1, $"the balls came: {balls}");
        Check(bench.Results[0].meanMs > 0f && bench.Report.Contains("struck by 3 balls"), $"it was measured:\n{bench.Report}");
        Check(UnityEngine.Object.FindObjectsByType<RuptureProjectile>().Length == 0, "and no ball is left");
        bench.Free();
        File.Delete(BenchFile);
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
    }

    /// <summary>What is chosen in the editor is measured as it is set, with what the scene keeps under it.</summary>
    [Test]
    public async Task BenchmarkTakesWhatIsChosen()
    {
        var one = Column();
        one.Set("piece_life", 7f);
        Enter(one, new Vector3(3f, 0f, 0f));
        foreach (var under in one.GetChildren()) under.Owner = one.Owner;
        var copied = BenchScene.Of(one);
        var made = copied.Instantiate<RuptureObject>();
        Check(made.GetChildCount() == one.GetChildCount() && Mathf.IsEqualApprox(made.Get("piece_life").AsSingle(), 7f), $"the copy is as it was set, with its {one.GetChildCount()} meshes: {made.GetChildCount()}");
        made.Free();
        var bench = await Measured(Bench(copied, 2));
        Check(bench.Report.Contains(one.Name + ", a breakable object"), "the report names it");
        Check(bench.Results[0].pieces > 10, $"and it broke: {bench.Results[0].pieces}");
        bench.Free();
        var house = RuptureSamples.Building();
        house.Structure = house.BakeParts();
        copied = BenchScene.Of(house);
        house.Free();
        bench = await Measured(Bench(copied, 1));
        Check(bench.Report.Contains("a baked building of") && bench.Results[0].pieces > 100, $"a building is measured as one: {bench.Results[0].pieces}");
        bench.Free();
        File.Delete(BenchFile);
        File.Delete(Path.ChangeExtension(BenchFile, ".csv"));
    }
}
