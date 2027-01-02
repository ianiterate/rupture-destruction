using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Bench;

namespace Rupture;

// The measuring itself: each run stands its copies, waits for their cuts, breaks them, and reads the frames that follow.
public partial class RuptureBench : IBenchmarkRun
{
    const double LongestWait = 120.0;       // s, for things to be cut
    const float Lead = 1f;                  // s measured of what only stands there

    readonly List<RuptureBenchmarkResult> results = new();
    BenchClock clock;
    RuptureLimits limits;
    BenchStage stage;
    BenchSampler sampler;
    BenchCopies copies;
    float emptyMs, emptyCardMs;
    long emptyBytes;
    int mostDebris;
    bool measured;      // (whether RupturePerf was on)

    bool OfBuildings => copies is BuildingCopies || (Template == null ? Buildings : Template.GetState().GetNodeCount() > 0 && IsBuilding(Template));

    bool IBenchmarkRun.OfBuildings => OfBuildings;

    string IBenchmarkRun.Broken => copies?.Broken ?? string.Empty;

    string IBenchmarkRun.Earlier => string.IsNullOrEmpty(CompareWith) ? string.Empty : ProjectSettings.GlobalizePath(CompareWith);

    string IBenchmarkRun.WhereShort => OS.HasFeature("editor") ? "from the editor" : OS.IsDebugBuild() ? "debug build" : "release build";

    string IBenchmarkRun.Where
    {
        get
        {
            string game = OS.HasFeature("editor") ? "a game run from the editor (an exported game is faster: measure there for numbers to rely on)" : OS.IsDebugBuild() ? "a debug build" : "a release build";
            var size = DisplayServer.WindowGetSize();
            return string.Create(CultureInfo.InvariantCulture, $"Ran in {game}, Godot {Engine.GetVersionInfo()["string"]}, {RenderingServer.GetCurrentRenderingDriverName()}, {RenderingServer.GetCurrentRenderingMethod()}{System.Environment.NewLine}")
                + string.Create(CultureInfo.InvariantCulture, $"{OS.GetProcessorName()}, {RenderingServer.GetVideoAdapterName()}, {size.X} x {size.Y}, shadows {(Shadows ? "on" : "off")}, physics step {(clock?.StepSeconds ?? 0f) * 1000f:0.#} ms");
        }
    }

    // (A scene is only what it says it is once it is made.)
    static bool IsBuilding(PackedScene scene)
    {
        var made = scene.Instantiate();
        bool building = made is RuptureBuilding;
        made.Free();
        return building;
    }

    /// <summary>Begins to measure. Nothing happens while it is measuring already.</summary>
    public void Begin()
    {
        if (!IsRunning && IsInsideTree()) _ = MeasureOrSay();
    }

    async Task MeasureOrSay()
    {
        IsRunning = true;
        try { await Measure(); }
        catch (OperationCanceledException) { GD.Print("Rupture benchmark: stopped."); }
        catch (Exception e)
        {
            GD.PushError($"Rupture benchmark: {e}");
            if (IsRunning) Finish();
            if (QuitWhenDone) GetTree().Quit(2);
        }
    }

    async Task Measure()
    {
        results.Clear();
        Report = Comparison = string.Empty;
        copies = OfBuildings ? new BuildingCopies(Template, BuildingCounts, Rubble, Math.Max(0, StandBy)) { Marks = Marks, Strikes = Strikes, With = OfTheBuildings() } : new ObjectCopies(Template, Counts, Pieces, Spacing);
        measured = RupturePerf.Enabled;
        RupturePerf.Enabled = true;
        stage?.Dispose();
        stage = new BenchStage(this, Shadows);
        RuptureLoop.Need(this);
        clock = new BenchClock();
        sampler = new BenchSampler(GetViewport());
        stage.Say("Rupture benchmark: measuring the empty stage");
        await Sample(Lead, 10, 0L);
        emptyMs = sampler.Mean;
        emptyCardMs = sampler.CardMean;
        emptyBytes = InUse();
        // Once unmeasured: the first break pays for what the engine and the graphics card prepare only once.
        if (copies.Runs().FirstOrDefault() is { } first) await RunOnce(first);
        foreach (var run in copies.Runs())
        {
            if (StopAbove > 0f && results.Exists(r => r.meanMs > StopAbove && r.objects < run.objects)) break;
            await RunOnce(run);
            results.Add(run);
        }

        Comparison = BenchmarkCompare.With(this, out bool slower);
        IsSlower = slower;
        Report = BenchmarkReport.Text(this, emptyMs, emptyCardMs) + Comparison;
        BenchmarkReport.Write(this, emptyMs);
        GD.Print($"{Report}\nWritten to {ReportPath}");
        string said = BenchmarkReport.Lines(this);
        Finish();
        stage.Keep(said);
        EmitSignal(SignalName.Finished, Report);
        if (QuitWhenDone) GetTree().Quit(IsSlower ? 1 : 0);
    }

    // What a RuptureLimits has goes to one of this scene; the rest is for the buildings.
    Godot.Collections.Dictionary OfTheBuildings()
    {
        limits?.Free();
        limits = null;
        var rest = new Godot.Collections.Dictionary();
        var all = new RuptureLimits { Name = "Limits" };
        foreach (var (name, value) in With ?? [])
        {
            if (all.Get(name.AsStringName()).VariantType == Variant.Type.Nil) { rest[name] = value; continue; }
            all.Set(name.AsStringName(), value);
            limits = all;
        }

        if (limits == null) all.Free(); else AddChild(limits);
        return rest;
    }

    async Task RunOnce(RuptureBenchmarkResult run)
    {
        stage.Say($"Rupture benchmark: {copies.Says(run)}");
        long made = Stopwatch.GetTimestamp();
        stage.Begin();
        copies.Stand(run, stage);
        RuptureRepeat.Renew();
        // (A cut that never ends is not waited for: the run then shows that nothing broke.)
        while (!copies.AreReady && Since(made) < LongestWait) await Frame();
        run.readySeconds = (float)Since(made);
        // The game's time stands still for that wait, or each run would break its copies at another moment.
        BenchClock.Hold();
        while (Since(made) < Math.Max(copies.StandFor, run.readySeconds + Stood)) await Frame();
        BenchClock.Go();
        copies.Ready(run);

        stage.Say(null);
        run.standingMb = Megabytes(InUse() - emptyBytes);
        await Sample(Lead, 3, 0L);
        run.standingMs = sampler.Mean;

        long struck = Stopwatch.GetTimestamp();
        copies.Break(run);
        run.breakMs = (float)(Since(struck) * 1000.0);
        int before = RuptureDebris.Active;      // (specks the buildings warm the graphics card with)
        if (copies.LiesFor > 0f)
        {
            await Sample(copies.LiesFor, 0, 0L);
            await Sample(2f * Lead, 0, 0L);
            (run.standingMs, struck) = (sampler.Mean, 0L);
        }

        // (From the break itself: the frame it is in is the one that stutters.)
        await Sample(Seconds > 0f ? Seconds : OfBuildings ? 8f : 5f, 0, struck, copies.Step);
        sampler.Fill(run);
        run.debris = OfBuildings ? Math.Max(0, mostDebris - before) : 0;
        copies.Count(run);
        run.memoryMb = Megabytes(InUse() - emptyBytes);
        stage.Clear();
        await Frame();
        await Frame();
    }

    // Reads a fixed number of frames, one for each physics step in the time, after leaving some to settle.
    async Task Sample(float time, int settle, long from, Action eachStep = null)
    {
        for (int i = 0; i < settle; i++) await Frame();
        mostDebris = 0;
        sampler.Begin(from != 0L ? from : Stopwatch.GetTimestamp());
        int frames = Math.Max(5, Mathf.RoundToInt(time / clock.StepSeconds));
        for (int i = 0; i < frames; i++)
        {
            eachStep?.Invoke();
            await Frame();
            sampler.Frame();
            mostDebris = Math.Max(mostDebris, RuptureDebris.Active);
        }
    }

    async Task Frame()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsRunning) throw new OperationCanceledException();
    }

    // The memory in use now, the engine's own and the scripts', once what is no longer used is gone. (An exported release does not count the engine's.)
    static long InUse()
    {
#pragma warning disable S1215 // On purpose, and never while frames are measured.
        GC.Collect();
#pragma warning restore S1215
        return OS.IsDebugBuild() ? (long)OS.GetStaticMemoryUsage() + GC.GetTotalMemory(false) : 0L;
    }

    static double Since(long moment) => Stopwatch.GetElapsedTime(moment).TotalSeconds;

    static float Megabytes(long bytes) => bytes / (1024f * 1024f);

    // Puts back what measuring changed.
    void Finish()
    {
        IsRunning = false;
        clock?.Dispose();
        clock = null;
        RupturePerf.Enabled = measured;
        stage?.Clear();
        (copies as IDisposable)?.Dispose();
        copies = null;
    }
}
