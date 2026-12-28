using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Rupture
{
    // What the benchmark reads each frame: the frame's time, the graphics card's time and the renderer's counts.
    sealed class BenchmarkSampler : IDisposable
    {
        const double ToMs = 1e-6;   // recorders report times in nanoseconds

        readonly List<float> frames = new();
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly ProfilerRecorder draws, batches, setPass, triangles, casters, gpu, physics;
        double gpuSum, gpuWorst, mainSum, renderSum, physicsSum, drawSum, batchSum, setPassSum, triangleSum, casterSum;
        int gpuFrames, cpuFrames, physicsFrames, countFrames;
        double last;

        public BenchmarkSampler()
        {
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time");
            physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate");
        }

        public int Frames => frames.Count;

        // Forget what was read, and start Rupture's own timers again. The first frame read is timed from a
        // moment given, so that it can take in work done just before.
        public void Begin(double from)
        {
            frames.Clear();
            gpuSum = gpuWorst = mainSum = renderSum = physicsSum = drawSum = batchSum = setPassSum = triangleSum = casterSum = 0.0;
            gpuFrames = cpuFrames = physicsFrames = countFrames = 0;
            RupturePerf.ResetTotals();
            last = from;
        }

        // Read the frame that just ended.
        public void Frame()
        {
            // (By the clock: the game's own time is stepped evenly while the benchmark runs.)
            double now = Time.realtimeSinceStartupAsDouble;
            frames.Add((float)((now - last) * 1000.0));
            last = now;
            FrameTimingManager.CaptureFrameTimings();
            double card = 0.0;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                card = timing[0].gpuFrameTime;
                if (timing[0].cpuMainThreadFrameTime > 0.0)
                {
                    mainSum += timing[0].cpuMainThreadFrameTime;
                    renderSum += timing[0].cpuRenderThreadFrameTime;
                    cpuFrames++;
                }
            }
            if (card <= 0.0 && gpu.Valid) card = gpu.LastValue * ToMs;
            if (card > 0.0) { gpuSum += card; gpuWorst = Math.Max(gpuWorst, card); gpuFrames++; }
            if (physics.Valid && physics.LastValue > 0) { physicsSum += physics.LastValue * ToMs; physicsFrames++; }
            if (!draws.Valid) return;
            drawSum += draws.LastValue;
            if (batches.Valid) batchSum += batches.LastValue;
            if (setPass.Valid) setPassSum += setPass.LastValue;
            if (triangles.Valid) triangleSum += triangles.LastValue;
            if (casters.Valid) casterSum += casters.LastValue;
            countFrames++;
        }

        // Mean frame time of what was read, ms.
        public float Mean
        {
            get
            {
                if (frames.Count == 0) return 0f;
                double sum = 0.0;
                foreach (float f in frames) sum += f;
                return (float)(sum / frames.Count);
            }
        }

        public float GpuMean => gpuFrames > 0 ? (float)(gpuSum / gpuFrames) : 0f;

        // Everything read since Begin, as the part of a result that covers the frames after the break.
        public void Fill(RuptureBenchmarkResult result)
        {
            if (frames.Count == 0) return;
            var sorted = new List<float>(frames);
            sorted.Sort();
            result.meanMs = Mean;
            result.medianMs = sorted[sorted.Count / 2];
            result.onePercentMs = sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Count * 0.99f) - 1, 0, sorted.Count - 1)];
            result.worstMs = sorted[sorted.Count - 1];
            result.gpuMs = GpuMean;
            result.gpuWorstMs = (float)gpuWorst;
            if (cpuFrames > 0) { result.mainThreadMs = (float)(mainSum / cpuFrames); result.renderThreadMs = (float)(renderSum / cpuFrames); }
            if (physicsFrames > 0) result.physicsMs = (float)(physicsSum / frames.Count);
            if (countFrames > 0)
            {
                result.drawCalls = (float)(drawSum / countFrames);
                result.batches = (float)(batchSum / countFrames);
                result.setPassCalls = (float)(setPassSum / countFrames);
                result.triangles = (float)(triangleSum / countFrames);
                result.shadowCasters = (float)(casterSum / countFrames);
            }
            result.steps = RupturePerf.PerFrame(frames.Count);
        }

        public void Dispose()
        {
            draws.Dispose(); batches.Dispose(); setPass.Dispose(); triangles.Dispose(); casters.Dispose(); gpu.Dispose(); physics.Dispose();
        }
    }
}
