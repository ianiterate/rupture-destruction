using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Measures what breaking costs on the machine it runs on. For each number in <see cref="counts"/> it stands
    /// that many objects on a stage of its own, breaks them all in the same frame, and records the frame time,
    /// the frame rate, the graphics card's time and what the renderer drew over the seconds that follow. The
    /// report is shown on screen, logged and written to <see cref="ReportPath"/>, with a .csv beside it.
    /// <para>Every run does the same work: the game's time moves one physics step each frame, a fixed number of
    /// frames is measured, and the objects are cut from the same seed, so two runs differ only in how long the
    /// work took. Each result carries a <see cref="RuptureBenchmarkResult.checksum"/> of where the pieces ended
    /// to prove it. Set <see cref="compareWith"/> to see each number against an earlier run.</para>
    /// <para>Put it in an empty scene and press Play, choose Window > Rupture > Benchmark, or call
    /// <see cref="Run(BreakableObject)"/>. Measure in a built game for numbers to rely on: the Editor adds its own work to every
    /// frame. While it runs the frame rate is uncapped and other cameras are switched off; both are put back.</para>
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Benchmark")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "A component: its sampler is released when the measuring ends, and in OnDisable if it is stopped half way.")]
    [HelpURL(Manual.Components + "RuptureBenchmark.md")]
    [DisallowMultipleComponent]
    public partial class RuptureBenchmark : MonoBehaviour
    {
        /// <summary>The object that is stood up and broken: a prefab or an object in the scene. Empty: a concrete block of 1 x 2 x 1 m.</summary>
        [Tooltip("The object that is stood up and broken: a prefab or an object in the scene. Empty: a concrete block of 1 x 2 x 1 m.")]
        public BreakableObject template;
        /// <summary>How many objects are broken at once, one run for each number, in this order.</summary>
        [Tooltip("How many objects are broken at once, one run for each number, in this order.")]
        public int[] counts = { 1, 10, 25, 50, 100, 200 };
        /// <summary>How many pieces the block breaks into (a template keeps its own number).</summary>
        [Range(2, 1000), Tooltip("How many pieces the block breaks into (a template keeps its own number).")]
        public int pieces = 30;
        /// <summary>A baked building to bring down instead of breaking objects: a prefab or one in the scene. Each number in Building Counts is then run once for each entry of Rubble.</summary>
        [Header("Buildings"), Tooltip("A baked building to bring down instead of breaking objects: a prefab or one in the scene. Each number in Building Counts is then run once for each entry of Rubble.")]
        public Baked.BakedBuilding building;
        /// <summary>How many buildings are brought down at once, in this order.</summary>
        [Tooltip("How many buildings are brought down at once, in this order.")]
        public int[] buildingCounts = { 1, 4 };
        /// <summary>How many more copies of the building stand beside them and stay up: what a street of buildings costs while only some of them fall.</summary>
        [Min(0), Tooltip("How many more copies of the building stand beside them and stay up: what a street of buildings costs while only some of them fall.")]
        public int standBy;
        /// <summary>How many bullet marks each building that falls gets before it is measured, spread over its sides: what marks cost. A scene keeps 500 at most, unless a <see cref="RuptureMarks"/> in it says more.</summary>
        [Min(0), Tooltip("How many bullet marks each building that falls gets before it is measured, spread over its sides: what marks cost. A scene keeps 500 at most, unless a Rupture Marks in it says more.")]
        public int marks;
        /// <summary>How many balls of two tonnes strike the rubble of each building that fell, one every 0.4 s: what it costs to break it again (with <see cref="Baked.BakedBuilding.rubbleBreaks"/> on). The rubble is then measured in place of the collapse: standing, it lies still, and after the break the balls come. 0: the collapse is measured.</summary>
        [Min(0), Tooltip("How many balls of two tonnes strike the rubble of each building that fell, one every 0.4 s: what it costs to break it again (with Rubble Breaks on). The rubble is then measured in place of the collapse: standing, it lies still, and after the break the balls come. 0: the collapse is measured.")]
        public int strikes;
        /// <summary>The chunk sizes and amounts the buildings crumble into, one run for each: how the rubble's look changes what a collapse costs.</summary>
        [Tooltip("The chunk sizes and amounts the buildings crumble into, one run for each: how the rubble's look changes what a collapse costs.")]
        public BenchmarkRubble[] rubble = { new(1f, 0f), new(1f, 1f), new(0.5f, 1f), new(2.5f, 1f), new(4f, 1f), new(1f, 2f), new(1f, 4f) };
        /// <summary>How long the frames are measured after each break, seconds of the game's time: one frame for each physics step in it.</summary>
        [Header("Measuring"), Min(0.5f), Tooltip("How long the frames are measured after each break, seconds of the game's time: one frame for each physics step in it.")]
        public float seconds = 5f;
        /// <summary>The distance between two objects on the stage, m.</summary>
        [Min(0.1f), Tooltip("The distance between two objects on the stage, m.")]
        public float spacing = 3f;
        /// <summary>The larger numbers are skipped once a run's mean frame takes longer than this, ms (0: every number is run).</summary>
        [Min(0f), Tooltip("The larger numbers are skipped once a run's mean frame takes longer than this, ms (0: every number is run).")]
        public float stopAbove = 200f;
        /// <summary>Whether the stage's light casts shadows: every loose piece is then drawn a second time, into the shadow map.</summary>
        [Tooltip("Whether the stage's light casts shadows: every loose piece is then drawn a second time, into the shadow map.")]
        public bool shadows = true;
        /// <summary>Start measuring as soon as the scene plays. Off: call <see cref="Begin"/>.</summary>
        [Tooltip("Start measuring as soon as the scene plays. Off: call Begin.")]
        public bool startOnPlay = true;
        /// <summary>Close the game (or stop Play mode) when the report is written: for a run from a script.</summary>
        [Tooltip("Close the game (or stop Play mode) when the report is written: for a run from a script.")]
        public bool quitWhenDone;
        /// <summary>The file the report is written to. Empty: rupture-benchmark.txt in the game's own data folder, or rupture-benchmark-buildings.txt for buildings.</summary>
        [Tooltip("The file the report is written to. Empty: rupture-benchmark.txt in the game's own data folder, or rupture-benchmark-buildings.txt for buildings.")]
        public string reportFile = "";
        /// <summary>The .csv of an earlier run to compare with. Empty: the one this run is about to replace, if there is one.</summary>
        [Tooltip("The .csv of an earlier run to compare with. Empty: the one this run is about to replace, if there is one.")]
        public string compareWith = "";
        /// <summary>A time counts as slower or faster than the earlier run's when it differs by more than this share of it.</summary>
        [Range(0.01f, 1f), Tooltip("A time counts as slower or faster than the earlier run's when it differs by more than this share of it.")]
        public float tolerance = 0.1f;

        /// <summary>Raised when every run is done and the report is written.</summary>
        public event System.Action<RuptureBenchmark> Finished;

        /// <summary>What each run measured, in the order they ran.</summary>
        public IReadOnlyList<RuptureBenchmarkResult> Results => results;

        /// <summary>The report as text (empty until the runs are done).</summary>
        public string Report { get; private set; } = string.Empty;

        /// <summary>The comparison with the earlier run as text (empty when there was none to compare with).</summary>
        public string Comparison { get; private set; } = string.Empty;

        /// <summary>Whether any time of this run was slower than the earlier run's by more than <see cref="tolerance"/>: for a script that must fail when breaking got slower.</summary>
        public bool IsSlower { get; private set; }

        /// <summary>Whether it is measuring now.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>The file the report is written to.</summary>
        public string ReportPath => string.IsNullOrEmpty(reportFile) ? System.IO.Path.Combine(Application.persistentDataPath, building ? "rupture-benchmark-buildings.txt" : "rupture-benchmark.txt") : reportFile;

        readonly List<RuptureBenchmarkResult> results = new();
        readonly List<BreakableObject> standing = new();
        BenchmarkSampler sampler;
        RuptureBenchmarkScreen screen;
        float emptyMs, emptyGpuMs;
        long emptyBytes;

        /// <summary>
        /// Measure now, in a scene that is playing: makes a benchmark with the default settings and starts it.
        /// </summary>
        /// <param name="template">The object to stand up and break. Null: a concrete block.</param>
        /// <returns>The benchmark, whose <see cref="Finished"/> tells when its <see cref="Report"/> is ready.</returns>
        public static RuptureBenchmark Run(BreakableObject template = null)
        {
            var holder = new GameObject("Rupture Benchmark");
            holder.SetActive(false);
            var benchmark = holder.AddComponent<RuptureBenchmark>();
            benchmark.template = template;
            holder.SetActive(true);
            return benchmark;
        }

        /// <summary>
        /// Measure whole collapses now, in a scene that is playing: brings copies of a baked building down, once for
        /// each entry of <see cref="rubble"/>.
        /// </summary>
        /// <param name="building">The baked building to copy: a prefab or one in the scene.</param>
        /// <returns>The benchmark, whose <see cref="Finished"/> tells when its <see cref="Report"/> is ready.</returns>
        public static RuptureBenchmark Run(Baked.BakedBuilding building)
        {
            var holder = new GameObject("Rupture Benchmark");
            holder.SetActive(false);
            var benchmark = holder.AddComponent<RuptureBenchmark>();
            benchmark.building = building;
            benchmark.seconds = 8f;   // the collapse itself takes three
            holder.SetActive(true);
            return benchmark;
        }

        void Start()
        {
            if (startOnPlay) Begin();
        }

        /// <summary>Start measuring. Does nothing while a measurement is under way.</summary>
        public void Begin()
        {
            if (IsRunning || !isActiveAndEnabled) return;
            StartCoroutine(Measure());
        }

        void OnDisable()
        {
            if (!IsRunning) return;
            // Stopped half way: leave the scene and the settings as they were found.
            StopAllCoroutines();
            Finish();
        }

        IEnumerator Measure()
        {
            IsRunning = true;
            results.Clear();
            Report = string.Empty;
            SetUp();
            Say("Rupture benchmark: measuring the empty stage");
            // The frames fall half way between two steps from here on. Begun close to a step, rounding would now and then give a
            // frame no step and the next one two, and a run would end a step earlier or later than another.
            Time.captureDeltaTime = 1.5f * Time.fixedDeltaTime - (float)(Time.timeAsDouble - Time.fixedTimeAsDouble);
            yield return null;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Sample(1f, 3, 0.0);
            emptyMs = sampler.Mean;
            emptyGpuMs = sampler.GpuMean;
            emptyBytes = InUse();
            if (building) yield return RunBuildings();
            else yield return RunObjects();
            Comparison = BenchmarkCompare.With(this, out bool slower);
            IsSlower = slower;
            Report = BenchmarkReport.Text(this, emptyMs, emptyGpuMs) + Comparison;
            BenchmarkReport.Write(this, emptyMs);
            Debug.Log($"{Report}\nWritten to {ReportPath}", this);
            Finish();
            Say(BenchmarkReport.Lines(this));
            Finished?.Invoke(this);
            if (quitWhenDone) Quit();
        }

        IEnumerator RunObjects()
        {
            foreach (int count in counts)
            {
                if (count <= 0) continue;
                var result = new RuptureBenchmarkResult { objects = count };
                yield return RunOnce(result);
                results.Add(result);
                if (stopAbove > 0f && result.meanMs > stopAbove) break;
            }
        }

        // One run: stand the objects, wait for their cuts, measure them standing, break them, measure what follows.
        IEnumerator RunOnce(RuptureBenchmarkResult result)
        {
            Say($"Rupture benchmark: {result.objects} objects, cutting");
            float made = Time.realtimeSinceStartup;
            Stand(result.objects);
            RuptureWorld.Renew();   // (every run starts from the same physics)
            // (A cut that never ends, an unreadable mesh, is not waited for: the run then shows nothing broke.)
            while (!AllReady() && Time.realtimeSinceStartup - made < 120f) yield return null;
            result.readySeconds = Time.realtimeSinceStartup - made;

            Say(null);
            result.standingMb = Megabytes(InUse() - emptyBytes);
            yield return Sample(1f, 3, 0.0);
            result.standingMs = sampler.Mean;

            double struck = Time.realtimeSinceStartupAsDouble;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            BreakAll();
            result.breakMs = (float)clock.Elapsed.TotalMilliseconds;
            result.pieces = RuptureManager.LoosePieces;
            // (From the break itself: the frame it is in is the one that stutters.)
            yield return Sample(seconds, 0, struck);
            sampler.Fill(result);
            result.movingAtEnd = Moving();
            result.checksum = Checksum();
            result.memoryMb = Megabytes(InUse() - emptyBytes);

            Say($"Rupture benchmark: {result.objects} objects done, clearing the stage");
            Clear();
            yield return null;
            // (So the next run starts from a stage as empty as the first found it.)
            yield return Resources.UnloadUnusedAssets();
            yield return null;
        }

        // Memory in use now, bytes: the engine's own and the scripts', after what is no longer used was collected.
        // Only where the engine counts every allocation: a release build counts whole blocks, which reads several
        // times too high.
        static long InUse()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return 0L;
#pragma warning disable S1215 // On purpose: memory is read once what is no longer used is gone, and never while frames are measured.
            System.GC.Collect();
#pragma warning restore S1215
            return UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() + UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        }

        // Read a fixed number of frames, one for each physics step in the time, after leaving some to settle.
        // The first frame is timed from a moment given (0: from now).
        IEnumerator Sample(float time, int settle, double from, System.Action eachStep = null)
        {
            for (int i = 0; i < settle; i++) yield return null;
            sampler.Begin(from > 0.0 ? from : Time.realtimeSinceStartupAsDouble);
            int frames = Mathf.Max(5, Mathf.RoundToInt(time / Time.fixedDeltaTime));
            for (int i = 0; i < frames; i++)
            {
                eachStep?.Invoke();
                yield return null;
                sampler.Frame();
                mostDebris = Mathf.Max(mostDebris, RuptureDebris.Active);
            }
        }

        static float Megabytes(long bytes) => bytes / (1024f * 1024f);

        void Say(string text)
        {
            if (!screen) return;
            screen.text = text;
            // Nothing is drawn over the frames that are measured.
            screen.enabled = !string.IsNullOrEmpty(text);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
