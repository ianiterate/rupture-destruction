using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Pieces that are made before anything strikes the object, and wait switched off.</content>
public partial class Suite
{
    const string BenchWall = "res://demo/kit/bench_wall.tscn";

    RuptureObject Pot(Vector3 at, bool holds)
    {
        var pot = Vase();
        pot.Moves = false;
        pot.Set("hold_together", holds);
        pot.Set("pieces", 20);
        return Enter(pot, at);
    }

    // Where the pieces of one that just broke are, how fast they go and what they weigh.
    async Task<List<string>> Fallen(int ahead, bool holds)
    {
        var limits = new RuptureLimits();
        limits.Set("pieces_ahead", ahead);
        AddChild(limits);
        await Steps(1);
        var pot = Pot(new Vector3(0f, 2f, 0f), holds);
        await UntilCut(pot);
        if (ahead > 0) await Until(() => pot.Live.Ahead.Count == pot.Live.Cutting.arrays.Count, "its pieces are made ahead");
        else await Steps(10);
        Check(ahead > 0 || pot.Live.Ahead.Count == 0, "none is made ahead without room for them");
        Check(Loose(pot).Count == 0, "nothing is loose before the blow");
        pot.Break(pot.Position + (Vector3.Up * 0.3f), Vector3.Right);
        Check(ReadyPieces.Waiting == 0, "none waits any more");
        var told = new List<string>();
        foreach (var piece in Loose(pot)) told.Add($"{piece.name} {piece.mass:F4} {piece.transform.position} {piece.linearVelocity} {piece.gameObject.layer}");
        if (pot.Live.Held.objects is { } all) foreach (var piece in all) told.Add($"{piece.name} {piece.transform.position} {piece.transform.lossyScale} {piece.activeInHierarchy}");
        pot.Free();
        limits.Free();
        await Steps(2);
        return told;
    }

    /// <summary>An object breaks the same whether its pieces were made ahead or in the blow. (That they also fall the same is seen by the benchmark's sums.)</summary>
    [Test]
    public async Task PiecesMadeAheadAreTheSame()
    {
        Ground();
        foreach (bool holds in new[] { false, true })
        {
            var (without, with) = (await Fallen(0, holds), await Fallen(3000, holds));
            Check(without.Count > 10, $"it broke into {without.Count} pieces");
            Check(without.Count == with.Count, $"and into {with.Count}");
            for (int i = 0; i < without.Count; i++) Check(without[i] == with[i], $"{without[i]} is {with[i]}");
        }
    }

    /// <summary>The same blows bring the same collapse, to the last bit, however long a frame worked on making the pieces that waited.</summary>
    [Test]
    public async Task TheSameBlowsBringTheSameCollapse()
    {
        Ground();
        var limits = new RuptureLimits();
        AddChild(limits);
        AddChild(new RuptureRepeat());
        var ends = new List<string>();
        foreach (float time in new[] { 0.05f, 5f, 0.5f })
        {
            limits.Set("pieces_ahead_time", time);
            await Steps(1);
            // (Before they are made, as at the start of a level: in the time they take, this world goes on.)
            RuptureRepeat.Renew();
            await Steps(3);
            var walls = new List<RuptureObject>();
            for (int i = 0; i < 4; i++)
            {
                var wall = GD.Load<PackedScene>(BenchWall).Instantiate<RuptureObject>();
                wall.Name = $"Wall {i}";
                wall.Position = new Vector3(i * 4.5f, wall.Position.Y, 0f);
                AddChild(wall);
                walls.Add(wall);
            }

            foreach (var wall in walls) await UntilCut(wall);
            // (Room is for three of them: the fourth has its pieces made in the blow, and must come down the same all the same.)
            await Until(() => walls.FindAll(w => w.Live.PiecesWait).Count >= 3, "three wait ready");
            foreach (var wall in walls) wall.Live.Strike(wall.Live.transform.position, new UnityEngine.Vector3(0f, 0f, 8f), wall.Live.BreakEnergy * 0.3f);
            await Steps(150);
            var told = new List<string>();
            foreach (var wall in walls) foreach (var piece in Loose(wall)) told.Add($"{piece.name} {piece.position.x:R} {piece.position.y:R} {piece.position.z:R}");
            Check(told.Count > 100, $"{told.Count} pieces came loose");
            ends.Add(string.Join("\n", told));
            foreach (var wall in walls) wall.Free();
            await Steps(3);
        }

        Check(ends[1] == ends[0] && ends[2] == ends[0], "every round ends where the first did");
    }
}
