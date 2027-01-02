using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Rupture;
using Rupture.Baked;
using UnityEngine;

/// <summary>
/// What Rupture's own benchmark cannot stand up by itself, measured the same way and written in the same table: walls in layers that are all struck
/// at once, heavy balls that go through brick walls one after another, and buildings that lose the foot of their front wall. The game's time moves one physics step each frame.
/// </summary>
public sealed class BenchWalls : MonoBehaviour
{
    const int Frames = 250, Standing = 50;
    readonly List<float> times = new();
    readonly List<GameObject> walls = new();
    readonly List<string> memory = new();
    readonly List<string> traced = new();
    double last;

    /// <summary>How long the walls have stood, all cut, when they are struck, s: as in a level in which the player first has to walk up to them.</summary>
    public float Stood { private get; set; }

    /// <summary>Whether it also says what Rupture itself did in each long frame after the blow. (That costs a little: not for a table.)</summary>
    public bool Traced { private get; set; }

    /// <summary>Measures, writes the table beside the report, and quits.</summary>
    /// <param name="wall">What is stood up: a wall in layers or of brick, or a baked building.</param>
    /// <param name="counts">How many at once, one run for each.</param>
    /// <param name="balls">How many balls each wall gets, one every six frames. 0: every layer is struck by itself, in one frame. A building loses the foot of its front wall instead.</param>
    /// <param name="report">The report's file; the table is a .csv beside it.</param>
    public void Run(GameObject wall, int[] counts, int balls, string report) => StartCoroutine(Measure(wall, counts, balls, report));

    IEnumerator Measure(GameObject wall, int[] counts, int balls, string report)
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale = new Vector3(400f, 1f, 400f);
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        var table = new List<string> { "objects,pieces,ready_s,standing_ms,break_ms,mean_ms,median_ms,one_percent_worst_ms,worst_ms,first_ms,checksum" };
        // (Once unmeasured: the first pays for what the engine prepares only once.)
        yield return Once(wall, counts[0], balls, null);
        foreach (int count in counts) yield return Once(wall, count, balls, table);
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            // (A page has no files: tools/web-bench.mjs reads it from the console.)
            foreach (string line in table.Concat(memory).Concat(traced)) Debug.Log("BENCH " + line);
            Debug.Log("BENCH end");
            yield break;
        }

        File.WriteAllLines(Path.ChangeExtension(report, ".csv"), table);
        File.WriteAllText(report, string.Join("\n", table.Concat(memory)));
        Application.Quit();
    }

    static float InUse() => (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() + GC.GetTotalMemory(true)) / 1048576f;

    IEnumerator Once(GameObject wall, int count, int balls, List<string> table)
    {
        float empty = InUse(), began = Time.realtimeSinceStartup;
        int side = Mathf.CeilToInt(Mathf.Sqrt(count));
        var building = wall.GetComponent<BakedBuilding>();
        var box = building ? building.structure.bounds : new Bounds(Vector3.zero, new Vector3(3f, 3f, 3f));
        float apart = Mathf.Max(box.size.x, box.size.z) * 2f;
        for (int i = 0; i < count; i++)
        {
            // (Under one of its own: a wall in layers stands its parts beside itself.)
            var holder = new GameObject("One").transform;
            holder.position = new Vector3((i % side - (side - 1) * 0.5f) * apart, -box.min.y, i / side * apart);
            Instantiate(wall, holder.position, Quaternion.identity, holder).SetActive(true);
            walls.Add(holder.gameObject);
        }

        Camera.main.transform.position = new Vector3(0f, box.size.y + side * 2f, -(box.size.y + 5f) - side * apart * 0.5f);
        Camera.main.transform.LookAt(new Vector3(0f, 1f, side * apart * 0.25f));
        Physics.SyncTransforms();
        yield return null;
        while (!Parts().All(part => part.IsReady) && Time.realtimeSinceStartup - began < 120f) yield return null;
        // (A building shows the scene its first rubble a second after it stands.)
        while (building && Time.realtimeSinceStartup - began < 1.5f) yield return null;
        float ready = Time.realtimeSinceStartup - began;
        int waiting = 0;
        float waited = ready;
        Begin();
        for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < Stood;)
        {
            Frame();
            int now = Waiting();
            if (now > waiting) { waiting = now; waited = Time.realtimeSinceStartup - began; }
            yield return null;
        }

        // (Without the first, in which the last cut may still be taken in.)
        string waitedFrames = times.Count > 2 ? $"; until then a frame took {times.Skip(2).Max().ToString("0.0", CultureInfo.InvariantCulture)} ms at most" : "";
        yield return Resources.UnloadUnusedAssets();
        for (int i = 0; i < 3; i++) yield return null;
        float took = InUse() - empty;
        yield return null;
        Begin();
        for (int i = 0; i < Standing; i++) { yield return null; Frame(); }
        float standing = times.Average();
        memory.Add($"{count}: {took.ToString("0.0", CultureInfo.InvariantCulture)} MB while it stands; {waiting} of them have all their pieces waiting, the last after {waited.ToString("0.0", CultureInfo.InvariantCulture)} s{waitedFrames}");

        // (What was made ready until here is not the blow's.)
        RupturePerf.Enabled = Traced;
        RupturePerf.Take();
        Begin();
        float broke = 0f;
        if (balls == 0)
        {
            foreach (var one in Buildings())
                one.RemoveBox(one.transform.position + new Vector3(box.center.x, box.min.y + 0.8f, box.min.z), Quaternion.identity, new Vector3(box.extents.x - 0.6f, 0.8f, 0.6f));
            foreach (var part in Parts()) part.Strike(part.GetComponent<Renderer>().bounds.center, new Vector3(0f, 0f, 6f), part.BreakEnergy * 0.3f);
            broke = (float)((Time.realtimeSinceStartupAsDouble - last) * 1000.0);
        }

        var thrown = new List<GameObject>();
        for (int i = 0; i < Frames; i++)
        {
            if (i % 6 == 0 && i / 6 < balls) foreach (var one in walls) thrown.Add(Ball(one.transform.position, i / 6));
            yield return null;
            Frame();
            if (!Traced) continue;
            string did = RupturePerf.Take();
            if (table != null && times[^1] > 12f) traced.Add($"trace {count}: frame {i} {times[^1].ToString("0.0", CultureInfo.InvariantCulture)} ms: {did}");
        }

        RupturePerf.Enabled = false;
        // (A page is judged by how many frames come late: tools/web-bench.mjs counts them.)
        if (table != null && Application.platform == RuntimePlatform.WebGLPlayer) traced.Add($"frames {count}: {string.Join(" ", times.Select(ms => ms.ToString("0.0", CultureInfo.InvariantCulture)))}");

        // (The blow's own frame and those in which the first rubble meets what stands.)
        float first = times.Take(10).Max();
        var sorted = times.OrderBy(ms => ms).ToArray();
        int pieces = Parts().Sum(part => part.Pieces.Count) + Buildings().Sum(one => one.PieceCount);
        uint sum = 2166136261u;
        foreach (var one in Buildings()) sum = (sum ^ (uint)one.StandingPieces) * 16777619u;
        foreach (var piece in Parts().SelectMany(part => part.Pieces))
            if (piece) for (int axis = 0; axis < 3; axis++) sum = (sum ^ (uint)Mathf.RoundToInt(piece.position[axis] * 100f)) * 16777619u;
        table?.Add(string.Join(",", new[] { ready, standing, broke, times.Average(), sorted[sorted.Length / 2], sorted[Mathf.CeilToInt(sorted.Length * 0.99f) - 1], sorted[^1], first }
            .Select(value => value.ToString("0.###", CultureInfo.InvariantCulture)).Prepend(pieces.ToString(CultureInfo.InvariantCulture)).Prepend(count.ToString(CultureInfo.InvariantCulture)).Append(sum.ToString("x8", CultureInfo.InvariantCulture))));
        foreach (var one in walls.Concat(thrown)) Destroy(one);
        walls.Clear();
        RubbleField.Clear();
        RuptureDebris.Clear();
        yield return null;
        yield return Resources.UnloadUnusedAssets();
        yield return null;
    }

    IEnumerable<BreakableObject> Parts() => walls.SelectMany(one => one.GetComponentsInChildren<BreakableObject>());

    // (By name: a version from before 0.5.0, which is measured against, does not say it.)
    static readonly System.Reflection.PropertyInfo waits = typeof(BreakableObject).GetProperty("PiecesWait");

    int Waiting() => waits == null ? 0 : Parts().Count(part => (bool)waits.GetValue(part));

    IEnumerable<BakedBuilding> Buildings() => walls.SelectMany(one => one.GetComponentsInChildren<BakedBuilding>());

    static GameObject Ball(Vector3 at, int number)
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.localScale = Vector3.one * 0.3f;
        ball.transform.position = at + new Vector3(number % 5 * 0.7f - 1.4f, number / 5 % 3 * 0.7f - 0.7f, -4f);
        var body = ball.AddComponent<Rigidbody>();
        body.mass = 60f;
        body.linearVelocity = new Vector3(0f, 0f, 35f);
        ball.AddComponent<RuptureProjectile>();
        return ball;
    }

    void Begin()
    {
        times.Clear();
        last = Time.realtimeSinceStartupAsDouble;
    }

    void Frame()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        times.Add((float)((now - last) * 1000.0));
        last = now;
    }
}
