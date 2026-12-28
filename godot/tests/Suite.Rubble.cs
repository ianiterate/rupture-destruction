using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Baked;

namespace Rupture.Tests;

/// <content>Small rubble of a building leaves after a while, where that is asked for.</content>
public partial class Suite
{
    const float Small = 400f;    // kg

    // A house brought down: most of its pieces weigh 100 to 400 kg.
    RuptureBuilding BringDown(float life, PieceEnd how, bool fromRest)
    {
        var house = House();
        house.Set("debris_below", 15f); house.Set("bodies_per_break", 400); house.Set("crushed_below", 0f);
        house.Set("piece_life", life); house.Set("piece_life_below", Small); house.Set("piece_end", (int)how); house.Set("life_from_rest", fromRest);
        house.Collapse(1f, 1f);
        return house;
    }

    static int SmallOnes(RuptureBuilding of) => of.Live.bodies.all.Count(b => b.active && b.rb.mass < Small);

    /// <summary>Small loose pieces and the chunks shrink away once their time is over, and the big ones stay.</summary>
    [Test]
    public async Task SmallRubbleShrinksAway()
    {
        var house = BringDown(5f, PieceEnd.Shrink, false);
        int most = 0, chunks = 0, shrinking = 0;
        for (int i = 0; i < 1200; i++)
        {
            await Steps(1);
            most = Math.Max(most, SmallOnes(house));
            chunks = Math.Max(chunks, UnityEngine.Object.FindAnyObjectByType<RuptureDebris>() ? RuptureDebris.Active : 0);
            foreach (var body in house.Live.bodies.all)
            {
                if (!body.active || !body.IsLeaving) continue;
                Check(body.rb.mass < Small, $"only small ones leave: {body.rb.mass} kg");
                if (body.shrunk > 0f) shrinking++;
            }
        }

        Check(most > 20 && chunks > 50 && shrinking > 50, $"there were small ones, and they shrank: {most}, {chunks} chunks, {shrinking}");
        Check(SmallOnes(house) == 0 && RuptureDebris.Active == 0, $"they are gone: {SmallOnes(house)} and {RuptureDebris.Active} are left");
        Check(house.Live.bodies.all.Any(b => b.active) || RubbleField.Triangles > 0, "the big ones lie there");
    }

    /// <summary>They can go at once too, counted from when they lie still. Without being asked none goes.</summary>
    [Test]
    public async Task SmallRubbleLeavesOnlyWhenAsked()
    {
        Check(new BakedBuilding().pieceLife == 0f, "off by default");
        var house = BringDown(3f, PieceEnd.Remove, true);
        await Steps(1200);
        Check(SmallOnes(house) == 0 && RuptureDebris.Active == 0, $"they are gone: {SmallOnes(house)} and {RuptureDebris.Active} are left");
        house.Restore();
        house.Set("piece_life", 0f);
        house.Collapse(1f, 1f);
        await Steps(600);
        Check(RuptureDebris.Active > 50, $"now the chunks stay: {RuptureDebris.Active}");
        Check(!house.Live.bodies.all.Any(b => b.active && b.IsLeaving), "and no part leaves");
    }

    /// <summary>Where every round has to be the same it still is: the rubble that goes, and what then comes down, go the same way each time.</summary>
    [Test]
    public async Task EveryRoundIsTheSameWithRubbleThatLeaves()
    {
        var house = BringDown(1.5f, PieceEnd.Shrink, true);
        AddChild(new RuptureRepeat());
        await Steps(3);
        uint first = 0;
        for (int round = 0; round < 3; round++)
        {
            RuptureBuilding.RestoreAll();
            await Steps(10);
            house.Collapse(1f, 1f);
            bool some = false;
            uint sum = 0;
            for (int i = 0; i < 10; i++)
            {
                await Steps(round == 1 ? 40 : 20);
                if (round == 1) continue;       // (one round goes on for longer, to be another world to come back from)
                sum = sum * 31 + Checksum(Array.Empty<Node3D>(), out _);
                some |= house.Live.bodies.all.Any(b => b.active && b.IsLeaving);
            }

            if (round == 0) first = sum;
            if (round != 1) Check(some, "some leave meanwhile");
            Check(round != 2 || sum == first, $"it goes the same way: {first:x8}, {sum:x8}");
        }
    }
}
