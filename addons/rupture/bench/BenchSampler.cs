using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace Rupture.Bench;

/// <summary>What the benchmark reads each frame: its time, the graphics card's, that of the physics, and how much was drawn.</summary>
sealed class BenchSampler
{
    readonly Rid view;
    readonly List<float> frames = new();
    double card, worstCard, scripts, physics, drawing, draws, triangles;
    long last;

    /// <summary>Initializes a new instance of the <see cref="BenchSampler"/> class.</summary>
    /// <param name="seen">What the frames are drawn in.</param>
    internal BenchSampler(Viewport seen)
    {
        view = seen.GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
    }

    /// <summary>The mean time of the frames read, ms.</summary>
    internal float Mean => frames.Count == 0 ? 0f : frames.Average();

    /// <summary>The mean time the graphics card took over them, ms.</summary>
    internal float CardMean => Each(card);

    /// <summary>Forgets what was read, and starts Rupture's own timers again.</summary>
    /// <param name="from">When the first frame began: it may take in work done just before.</param>
    internal void Begin(long from)
    {
        frames.Clear();
        card = worstCard = scripts = physics = drawing = draws = triangles = 0.0;
        RupturePerf.ResetTotals();
        last = from;
    }

    /// <summary>Reads the frame that just ended.</summary>
    internal void Frame()
    {
        long now = Stopwatch.GetTimestamp();
        frames.Add((float)Stopwatch.GetElapsedTime(last, now).TotalMilliseconds);
        last = now;
        double its = RenderingServer.ViewportGetMeasuredRenderTimeGpu(view);
        card += its;
        worstCard = Math.Max(worstCard, its);
        drawing += RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu();
        draws += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        triangles += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        if (RuptureLoop.Instance is not { } loop) return;
        physics += loop.PhysicsTime;
        scripts += loop.StepTime + loop.FrameTime + loop.PhysicsTime;
    }

    /// <summary>Writes down everything read since <see cref="Begin"/>.</summary>
    /// <param name="result">The run it was of.</param>
    internal void Fill(RuptureBenchmarkResult result)
    {
        if (frames.Count == 0) return;
        var sorted = new List<float>(frames);
        sorted.Sort();
        result.meanMs = Mean;
        result.medianMs = sorted[sorted.Count / 2];
        result.onePercentMs = sorted[Math.Clamp((int)Math.Ceiling(sorted.Count * 0.99) - 1, 0, sorted.Count - 1)];
        result.worstMs = sorted[^1];
        result.gpuMs = CardMean;
        result.gpuWorstMs = (float)worstCard;
        result.mainThreadMs = Each(scripts);
        result.renderThreadMs = Each(drawing);
        result.physicsMs = Each(physics);
        result.drawCalls = Each(draws);
        result.triangles = Each(triangles);
        result.steps = RupturePerf.PerFrame(frames.Count);
    }

    float Each(double sum) => frames.Count == 0 ? 0f : (float)(sum / frames.Count);
}
