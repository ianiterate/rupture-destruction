using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Rupture.Bench;

/// <summary>Copies of a baked building, brought down together from the ground up.</summary>
/// <param name="template">A scene whose root is a baked RuptureBuilding. Null: a tower of twelve storeys.</param>
/// <param name="counts">How many come down at once.</param>
/// <param name="rubble">The size and the number of the chunks they crumble into, one run for each.</param>
/// <param name="standBy">How many more stand beside them.</param>
sealed class BuildingCopies(PackedScene template, int[] counts, Vector2[] rubble, int standBy) : BenchCopies, IDisposable
{
    const float CollapseSeconds = 3f;
    static readonly Dictionary<bool, RuptureStructure> towers = new();      // (each baked once: one whose rubble breaks again has smaller pieces too)
    readonly List<RuptureBuilding> standing = new();
    BenchmarkBalls balls;
    RuptureBuilding made;

    /// <summary>How many bullet marks each that falls is given.</summary>
    internal int Marks { get; init; }

    /// <summary>How many balls strike the rubble of each that fell; 0: the collapse is measured.</summary>
    internal int Strikes { get; init; }

    /// <summary>Settings of the building for this benchmark, by their names; null for as it is.</summary>
    internal Godot.Collections.Dictionary With { get; init; }

    RuptureBuilding Model => made ??= template?.InstantiateOrNull<RuptureBuilding>() ?? new RuptureBuilding { Name = "Tower", Structure = Tower() };

    int PieceCount => Model.Structure?.Read()?.pieceCount ?? 0;

    /// <inheritdoc />
    internal override string Broken => $"{Model.Name}, a baked building of {PieceCount.ToString(CultureInfo.InvariantCulture)} pieces, brought down whole{(Marks > 0 ? $", with {Marks} bullet marks on each" : string.Empty)}{(Strikes > 0 ? $", and its rubble struck by {Strikes} balls" : string.Empty)}{Asked}";

    string Asked => With is { Count: > 0 } ? $" ({string.Join(", ", With.Select(one => $"{one.Key} {one.Value}"))})" : string.Empty;

    RuptureStructure Tower()
    {
        string setting = Settings.NameOf(nameof(Baked.BakedBuilding.rubbleBreaks));
        bool breaksAgain = With != null && With.TryGetValue(setting, out var asked) && asked.AsBool();
        if (towers.TryGetValue(breaksAgain, out var baked)) return baked;
        var tower = Samples.RuptureSamples.Tower();
        tower.Set(setting, breaksAgain);
        towers[breaksAgain] = baked = tower.BakeParts();
        tower.Free();
        return baked;
    }

    /// <inheritdoc />
    internal override IEnumerable<RuptureBenchmarkResult> Runs() =>
        counts.Where(n => n > 0).SelectMany(n => rubble.Select(chunks => new RuptureBenchmarkResult { objects = n, chunkSize = chunks.X, chunkAmount = chunks.Y }));

    /// <inheritdoc />
    internal override string Says(RuptureBenchmarkResult run) => string.Create(CultureInfo.InvariantCulture, $"{run.objects} buildings, chunk size {run.chunkSize:0.##}, amount {run.chunkAmount:0.##}");

    /// <inheritdoc />
    internal override bool AreReady => true;

    // (A building shows the scene its first rubble a second after it stands: not while frames are measured.)
    /// <inheritdoc />
    internal override float StandFor => 1.5f;

    /// <inheritdoc />
    internal override void Stand(RuptureBenchmarkResult run, BenchStage stage)
    {
        standing.Clear();
        var box = Model.Structure?.Read() is { } baked ? baked.bounds : new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.one);
        float apart = Mathf.Max(box.size.x, box.size.z) * 2f;
        var (places, half) = Square(run.objects + standBy, apart);      // (those that fall first)
        foreach (var at in places)
        {
            var one = (RuptureBuilding)Model.Duplicate();
            one.Set(Settings.NameOf(nameof(Baked.BakedBuilding.chunkSize)), run.chunkSize);
            one.Set(Settings.NameOf(nameof(Baked.BakedBuilding.chunkAmount)), run.chunkAmount);
            if (With != null) foreach (var (name, value) in With) one.Set(name.AsStringName(), value);
            one.Position = at + Vector3.Down * box.min.y;
            stage.Row.AddChild(one);
            standing.Add(one);
        }

        run.pieces = run.objects * PieceCount;
        float reach = half + apart;
        stage.Look(new Vector3(reach * 0.5f, box.size.y * 0.6f, reach * 1.3f + box.size.y), Vector3.Up * (box.size.y * 0.35f));
    }

    /// <inheritdoc />
    internal override void Ready(RuptureBenchmarkResult run)
    {
        for (int i = 0; i < run.objects; i++) if (standing[i].Live) BenchmarkMarks.Leave(standing[i].Live, Marks);
    }

    /// <inheritdoc />
    internal override float LiesFor => Strikes > 0 ? BenchmarkBalls.Settled : 0f;

    /// <inheritdoc />
    internal override void Step() => balls?.Step();

    /// <inheritdoc />
    internal override void Break(RuptureBenchmarkResult run)
    {
        balls = Strikes > 0 ? new BenchmarkBalls(standing.Take(run.objects).Where(one => one.Live).Select(one => one.Live).ToList(), Strikes) : null;
        for (int i = 0; i < run.objects; i++) standing[i].Collapse(1f, CollapseSeconds);
    }

    /// <inheritdoc />
    internal override void Count(RuptureBenchmarkResult run)
    {
        run.movingAtEnd = RuptureBuilding.MovingParts;
        var sum = new PlaceSum();
        foreach (var one in standing) sum.Add(one.Live ? one.Live.StandingPieces : 0);
        foreach (var one in standing)
        {
            if (!one.Live) continue;
            foreach (var body in one.Live.bodies.all) if (body.active) sum.Add(body.rb.position);
        }

        run.checksum = sum.Value;
        balls?.Clear();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Marks > 0) RuptureMarks.Clear();
        made?.Free();
    }
}
