using System.IO;
using System.Threading.Tasks;
using Godot;
using Rupture.Editor;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>The impact forecast: right about which way a change goes, the same from GDScript, and it leaves the building alone.</content>
public partial class Suite
{
    static ImpactPlan Planned(RuptureBuilding building, int copies, int falling) => new() { building = building, copies = copies, falling = falling, machine = 1f };

    static void Within(float value, float wanted, float share, string what) => Check(Mathf.Abs(value - wanted) <= wanted * share, $"{what}: {value}, {wanted} wanted");

    /// <summary>How large a bake is as the file it is saved in, bytes.</summary>
    internal static long SizeOnDisk(RuptureStructure baked)
    {
        string path = OwnFile("rupture-size-test.res");
        ResourceSaver.Save(baked, path, ResourceSaver.SaverFlags.Compress);
        long size = new FileInfo(path).Length;
        File.Delete(path);
        return size;
    }

    /// <summary>A sample of the parts finds the size of the building before it is baked.</summary>
    [Test]
    public static void ForecastFindsTheSizeBeforeTheBake()
    {
        var tower = RuptureSamples.Tower(4);
        var guess = RuptureImpact.Forecast(Planned(tower, 1, 1));
        Check(guess.SizeEstimated && tower.Structure == null, "it is not baked for it");
        tower.BakeParts();
        var sure = RuptureImpact.Forecast(Planned(tower, 1, 1));
        Check(!sure.SizeEstimated && sure.Pieces == tower.Structure.Read().pieceCount, $"baked, its size is known: {sure.Pieces}");
        Within(guess.Pieces, sure.Pieces, 0.15f, "the pieces");
        Within(guess.MemoryMb, sure.MemoryMb, 0.2f, "the memory");
        Within(guess.Mass, sure.Mass, 0.03f, "the mass");
        Within(sure.DiskMb * 1024f * 1024f, SizeOnDisk(tower.Structure), 0.25f, "the file");
        tower.Free();
    }

    /// <summary>Each change moves the numbers the way it does in a game, and trying it changes nothing.</summary>
    [Test]
    public static void ForecastFollowsEachChange()
    {
        var tower = RuptureSamples.Tower(4);
        tower.BakeParts();
        var one = RuptureImpact.Forecast(Planned(tower, 10, 1));
        var three = RuptureImpact.Forecast(Planned(tower, 10, 3));
        Check(three.FrameMs > one.FrameMs * 1.3f && three.MemoryMb < one.MemoryMb * 1.3f, $"more at once costs frame time: {one.FrameMs}, {three.FrameMs} ms, {one.MemoryMb}, {three.MemoryMb} MB");
        var designs = Planned(tower, 10, 1);
        designs.designs = 10;
        Check(RuptureImpact.Forecast(designs).MemoryMb > one.MemoryMb * 3f, "ten designs share nothing");
        var fine = Planned(tower, 10, 1);
        (fine.pieceMass, fine.maxPieces) = (75f, 200);
        var smaller = RuptureImpact.Forecast(fine);
        Check(smaller.Pieces > one.Pieces * 2 && smaller.MemoryMb > one.MemoryMb * 1.2f && Mathf.IsEqualApprox(tower.PieceMass, 300f), $"smaller pieces cost memory: {smaller.Pieces} pieces, {smaller.MemoryMb} MB");
        var slow = Planned(tower, 10, 1);
        slow.machine = 3f;
        Within(RuptureImpact.Forecast(slow).FrameMs, one.FrameMs * 3f, 0.01f, "a machine three times as slow");
        tower.Free();
    }

    /// <summary>The verdict says what fits and what to do about what does not, and GDScript is told the same.</summary>
    [Test]
    public static void ForecastSaysWhatFits()
    {
        var tower = RuptureSamples.Tower();
        var plan = Planned(tower, 10, 10);
        plan.targetFps = 144f;
        var heavy = RuptureImpact.Forecast(plan);
        Check(heavy.Verdict >= ImpactVerdict.Stutters && heavy.Advice.Count > 0 && heavy.MostAtOnce < 10, $"ten towers at once are too many:\n{heavy}");
        var said = tower.ForecastImpact(new Godot.Collections.Dictionary { ["copies"] = 10, ["falling"] = 10, ["target_fps"] = 144, ["machine"] = 1f });
        Check(said["verdict"].AsString() == $"{heavy.Verdict}" && Mathf.IsEqualApprox(said["frame_ms"].AsSingle(), heavy.FrameMs) && said["summary"].AsString().Contains("coming down at once"), $"GDScript is told the same:\n{said["summary"]}");
        said = tower.ForecastImpact(new Godot.Collections.Dictionary { ["piece_mass"] = 100f, ["pattern"] = "slabs" });
        Check(said["pieces"].AsInt32() > heavy.Pieces, "and can ask what if");
        var house = RuptureSamples.Building(2);
        plan = Planned(house, 1, 1);
        plan.targetFps = 30f;
        var easy = RuptureImpact.Forecast(plan);
        Check(easy.Verdict == ImpactVerdict.Smooth && easy.Summary.Contains("Smooth") && RuptureImpact.Compare(easy, heavy).Contains(" to "), $"a small house is no matter:\n{easy}");
        Check(RuptureImpact.Forecast(new ImpactPlan()) == null, "no building, no forecast");
        tower.Free();
        house.Free();
    }

    /// <summary>A benchmark from another machine says how much slower that is, and the copies in a scene are counted.</summary>
    [Test]
    public async Task ForecastLearnsFromABenchmark()
    {
        var tower = RuptureSamples.Tower(4);
        tower.BakeParts();
        float here = RuptureImpact.Forecast(Planned(tower, 2, 2)).FrameMs;
        string csv = OwnFile("rupture-impact-test.csv");
        await File.WriteAllTextAsync(csv, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"objects,standing_ms,mean_ms\n2,1,{1f + here * 2.5f}\n"));
        try { Within(RuptureImpact.MachineFrom(csv, tower.Structure.Read()), 2.5f, 0.02f, "the machine"); }
        finally { File.Delete(csv); }
        Check(RuptureImpact.MachineFrom(csv, tower.Structure.Read()) <= 0f, "no file, no answer");
        Check(RuptureImpact.CopiesInScene(tower, null) == 0, "it is in no scene");
        var other = (RuptureBuilding)tower.Duplicate();
        Enter(tower, Vector3.Zero);
        Enter(other, new Vector3(40f, 0f, 0f));
        Check(RuptureImpact.CopiesInScene(tower, null) == 2, $"two stand: {RuptureImpact.CopiesInScene(tower, null)}");
    }
}
