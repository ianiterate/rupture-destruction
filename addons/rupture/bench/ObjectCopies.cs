using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Rupture.Bench;

/// <summary>Copies of a breakable object, all struck in the same frame.</summary>
/// <param name="template">A scene whose root is a RuptureObject. Null: a block of concrete.</param>
/// <param name="counts">How many are broken at once, one run for each.</param>
/// <param name="pieces">How many pieces the block breaks into.</param>
/// <param name="apart">How far from each other they stand, m.</param>
sealed class ObjectCopies(PackedScene template, int[] counts, int pieces, float apart) : BenchCopies
{
    static readonly Vector3 block = new(1f, 2f, 1f);
    readonly List<RuptureObject> standing = new();

    /// <inheritdoc />
    internal override string Broken => template != null
        ? $"{template.GetState().GetNodeName(0)}, a breakable object"
        : $"a concrete block of 1 x 2 x 1 m, {pieces.ToString(CultureInfo.InvariantCulture)} pieces asked";

    /// <inheritdoc />
    internal override IEnumerable<RuptureBenchmarkResult> Runs() => counts.Where(n => n > 0).Select(n => new RuptureBenchmarkResult { objects = n });

    /// <inheritdoc />
    internal override string Says(RuptureBenchmarkResult run) => $"{run.objects} objects";

    /// <inheritdoc />
    internal override bool AreReady => standing.All(one => one.Live is not { } live || live.IsReady || !live.Cutting.CutsAhead);

    /// <inheritdoc />
    internal override void Stand(RuptureBenchmarkResult run, BenchStage stage)
    {
        standing.Clear();
        var (places, half) = Square(run.objects, apart);
        foreach (var at in places)
        {
            var one = template?.Instantiate<RuptureObject>() ?? Block();
            one.Position = at + Vector3.Up * one.Position.Y;        // (at the height it was made for)
            stage.Row.AddChild(one);
            standing.Add(one);
        }

        float reach = half + apart;
        stage.Look(new Vector3(0f, reach * 0.7f + 3f, reach * 1.5f + 6f), Vector3.Up);
    }

    RuptureObject Block()
    {
        var one = new RuptureObject { Name = "Block", Position = Vector3.Up * (block.Y * 0.5f), Matter = RuptureMatter.Preset("concrete") };
        one.Set(Settings.NameOf(nameof(BreakableObject.pieces)), pieces);
        one.Set(Settings.NameOf(nameof(BreakableObject.holdTogether)), false);
        one.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = block, Material = new StandardMaterial3D { AlbedoColor = new Color(0.6f, 0.6f, 0.58f) } } });
        return one;
    }

    // Low on one side, as by something driving through the row.
    /// <inheritdoc />
    internal override void Break(RuptureBenchmarkResult run)
    {
        foreach (var one in standing)
        {
            if (one.Live is not { } live) continue;
            var box = live.TryGetComponent<UnityEngine.Renderer>(out var drawn) ? drawn.bounds : new UnityEngine.Bounds(live.transform.position, UnityEngine.Vector3.one);
            live.Break(box.center + new UnityEngine.Vector3(-0.9f * box.extents.x, -0.3f * box.extents.y, 0f), new UnityEngine.Vector3(6f, 1f, 0f), live.BreakEnergy);
        }

        run.pieces = RuptureManager.LoosePieces;
    }

    /// <inheritdoc />
    internal override void Count(RuptureBenchmarkResult run)
    {
        var sum = new PlaceSum();
        foreach (var one in standing)
        {
            if (one.Live is not { } live) continue;
            foreach (var piece in live.Pieces)
            {
                if (!piece) continue;
                if (!piece.IsSleeping()) run.movingAtEnd++;
                sum.Add(piece.position);
            }
        }

        run.checksum = sum.Value;
    }
}
