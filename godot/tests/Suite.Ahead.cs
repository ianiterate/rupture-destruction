using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Pieces that are made before anything strikes the object, and wait switched off.</content>
public partial class Suite
{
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
}
