using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Baked;

namespace Rupture.Tests;

/// <content>Buildings that break from large to small: the storeys and rooms a bake finds, and what a landing makes of them.</content>
public partial class Suite
{
    /// <summary>The demo house has four storeys and a roof, each of several rooms, and the saved file keeps them.</summary>
    [Test]
    public static void BakeFindsStoreysAndRooms()
    {
        var baked = ResourceLoader.Load<RuptureStructure>(BakedHouse).Read();
        Check(baked.KnowsStoreys, "it was baked with them");
        var storeys = baked.elements.GroupBy(e => e.storey).OrderBy(s => s.Key).ToList();
        Check(string.Join(" ", storeys.Select(s => s.Key)) == "1 2 3 4 5", $"storeys {string.Join(" ", storeys.Select(s => s.Key))}");
        for (int i = 1; i < storeys.Count; i++)
            Check(Middle(storeys[i]) > Middle(storeys[i - 1]) + 1f, $"storey {i + 1} is above storey {i}");
        foreach (var room in baked.elements.GroupBy(e => e.room)) Check(room.Select(e => e.storey).Distinct().Count() == 1, $"room {room.Key} is in one storey");
        foreach (var storey in storeys.Take(4)) Check(storey.Select(e => e.room).Distinct().Count() is >= 2 and <= 8, $"storey {storey.Key} has {storey.Select(e => e.room).Distinct().Count()} rooms");

        static float Middle(IEnumerable<BakedElement> of) => of.Average(e => e.bounds.center.y);
    }

    /// <summary>
    /// What a landing block loses comes off as whole lengths of wall and whole floors, and not one storey of it stays standing.
    /// Without the setting it is crushed to small pieces.
    /// </summary>
    [Test]
    public async Task PartsBreakFromLargeToSmall()
    {
        var (walls, whole, standing) = await LoseTheLowestStorey(true);
        var before = await LoseTheLowestStorey(false);
        Check(walls >= 4, $"{walls} lengths of wall of several elements were loose at once");
        Check(whole >= 20, $"{whole} elements were loose whole at once");
        Check(whole > 2 * before.whole, $"many more than the {before.whole} without the setting");
        Check(standing == 0, $"{standing} parts still stand in storeys at the end");
    }

    // Takes the lowest storey away from under the three others. Returns how many parts of several elements of one room, and how
    // many single elements, were loose at once at most, and how many parts still stand in storeys at the end.
    async Task<(int walls, int whole, int standing)> LoseTheLowestStorey(bool largeToSmall)
    {
        Ground();
        var building = new RuptureBuilding { Name = "House", Structure = ResourceLoader.Load<RuptureStructure>(BakedHouse) };
        building.Set("large_to_small", largeToSmall);
        Enter(building, Vector3.Zero);
        var repeat = new RuptureRepeat();
        AddChild(repeat);
        await Steps(5);
        building.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1.5f, 0f)), new Vector3(20f, 2.4f, 20f));
        var live = building.Live;
        int walls = 0, whole = 0;
        for (int i = 0; i < 400; i++)
        {
            await Steps(1);
            var loose = live.bodies.all.Where(b => b.active).ToList();
            walls = Mathf.Max(walls, loose.Count(b => b.elements.Count > 1 && b.elements.Select(m => live.structure.elements[m].room).Distinct().Count() == 1));
            whole = Mathf.Max(whole, loose.Count(b => b.IsLoneElement));
        }

        int standing = live.bodies.all.Count(b => b.active && live.proppedParts.StandsInStoreys(b) && live.proppedParts.StandsTall(b));
        building.QueueFree();
        repeat.QueueFree();
        await Steps(3);
        return (walls, whole, standing);
    }

    /// <summary>A building from before there were storeys is named by the check, which bakes it again.</summary>
    [Test]
    public static void CheckAsksForStoreys()
    {
        var building = Rupture.Samples.RuptureSamples.Building(2);
        building.BakeParts();
        building.Set("large_to_small", true);
        var root = Level(building);
        Check(RuptureChecker.Check(root).Count == 0, "baked with its storeys it is well");
        var now = building.Structure;
        var older = now.Read();
        for (int m = 0; m < older.elements.Length; m++) older.elements[m].storey = older.elements[m].room = 0;
        building.Structure = new RuptureStructure();
        building.Structure.Fill(older, now.Matter, now.Summary, now.Stamp);
        Finds(root, building, false, "Large To Small is on", fixes: true);
        root.Free();
    }
}
