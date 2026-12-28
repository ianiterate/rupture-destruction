// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Rupture
{
    /// <summary>
    /// Time spent in named parts of the destruction code during the current frame, for a report of where a slow frame went.
    /// Costs two timestamps per measured call. The same parts stand in Unity's Profiler, as Rupture and the part's name.
    /// </summary>
    public static class RupturePerf
    {
        const double WorthSaying = 0.5;   // ms: a part of one frame that took less is left out

        // One part of the code, and how long it took.
        sealed class Part
        {
            public readonly string name;
            public readonly ProfilerMarker marker;
            public double inFrame, inTotal;   // ms
            public int callsInFrame, callsInTotal;

            public Part(string name)
            {
                this.name = name;
                marker = new ProfilerMarker("Rupture." + name);
            }

            public void Took(double ms)
            {
                inFrame += ms; callsInFrame++;
                inTotal += ms; callsInTotal++;
            }
        }

        static readonly Dictionary<string, Part> parts = new();

        /// <summary>Whether anything is measured. On in the Editor and in development builds, off in release builds, where a measured call then costs one test. Turn it on to log timings from a release build.</summary>
        public static bool Enabled { get; set; } = OnByItself;

        static bool OnByItself => Application.isEditor || Debug.isDebugBuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { parts.Clear(); Enabled = OnByItself; }

        /// <summary>One measured stretch of code: ends when disposed (use it in a using statement).</summary>
        public readonly struct Scope : IDisposable
        {
            readonly Part part; readonly long start;
            /// <summary>Initializes a new instance of the <see cref="Scope"/> struct, and starts measuring under a name.</summary>
            /// <param name="name">What is measured, as the frame's report shows it.</param>
            public Scope(string name)
            {
                part = Enabled ? PartOf(name) : null;
                start = part != null ? Stopwatch.GetTimestamp() : 0L;
                part?.marker.Begin();
            }

            /// <summary>Stops measuring and adds the time to the frame's report.</summary>
            public void Dispose()
            {
                if (part == null) return;
                part.marker.End();
                part.Took((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
            }
        }

        /// <summary>Measures the code until the returned scope is disposed: <c>using var _ = RupturePerf.Measure("My step");</c></summary>
        public static Scope Measure(string name) => new(name);

        /// <summary>Add time measured some other way (an engine stage timed from the player loop).</summary>
        public static void Add(string name, double ms)
        {
            if (Enabled) PartOf(name).Took(ms);
        }

        /// <summary>Start the running totals again.</summary>
        public static void ResetTotals()
        {
            foreach (var part in parts.Values) { part.inTotal = 0; part.callsInTotal = 0; }
        }

        /// <summary>Totals since the last reset as text, largest first.</summary>
        public static string Totals() => List(p => (p.inTotal, p.callsInTotal), 1.0);

        /// <summary>This frame's totals as text, largest first, and start the next frame.</summary>
        public static string Take()
        {
            string said = List(p => (p.inFrame, p.callsInFrame), WorthSaying);
            foreach (var part in parts.Values) { part.inFrame = 0; part.callsInFrame = 0; }
            return said;
        }

        // The totals since the last reset shared over a number of frames, as text, largest first: "Object.Break 0.42, ...".
        internal static string PerFrame(int frames)
        {
            var said = new List<string>();
            foreach (var part in Sorted(p => p.inTotal))
            {
                double each = part.inTotal / Math.Max(1, frames);
                if (each >= 0.005) said.Add($"{part.name} {each.ToString("F2", CultureInfo.InvariantCulture)}");
            }
            return string.Join(", ", said);
        }

        static string List(Func<Part, (double ms, int calls)> of, double least)
        {
            var said = new StringBuilder();
            foreach (var part in Sorted(p => of(p).ms))
            {
                var (ms, calls) = of(part);
                if (ms >= least) said.Append($"{part.name} {ms:F0} ms x{calls}, ");
            }
            return said.ToString();
        }

        static List<Part> Sorted(Func<Part, double> by)
        {
            var list = new List<Part>(parts.Values);
            list.Sort((a, b) => by(b).CompareTo(by(a)));
            return list;
        }

        static Part PartOf(string name)
        {
            if (!parts.TryGetValue(name, out var part)) parts[name] = part = new Part(name);
            return part;
        }
    }
}
