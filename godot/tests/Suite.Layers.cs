using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Bricks that rest on something, and a wall in layers.</content>
public partial class Suite
{
    // A part of a wall 4 m long and 3 m high, its foot on the ground.
    static RuptureObject Layer(string name, string matter, float thick, RuptureObject on)
    {
        var one = new RuptureObject { Name = name, Matter = RuptureMatter.Preset(matter), FixedTo = on };
        one.Set("pieces", 300);
        one.Set("loose_bricks_fall", true);
        one.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(4f, 3f, thick) }, MaterialOverride = grey });
        return one;
    }

    static int[] StandingIn(RuptureObject one, Rect2 place)
    {
        var held = one.Live.Held;
        return Enumerable.Range(0, held.objects.Length).Where(i => held.Stands(i) && place.HasPoint(Middle(one, i))).ToArray();
    }

    static Vector2 Middle(RuptureObject one, int i)
    {
        var middle = one.Live.Cutting.arrays[i].Centre;
        return new Vector2(middle.x, middle.y + 1.5f);
    }

    /// <summary>What hangs in a hole from the bricks above falls when Loose Bricks Fall is on, and stays when it is off, as it did.</summary>
    [Test]
    public async Task BricksDoNotHangFromThoseAbove()
    {
        var hanging = new Rect2(-0.4f, 1f, 0.8f, 0.9f);
        var frame = new Rect2(-1.2f, 0.4f, 2.4f, 1.5f);
        foreach (bool rests in new[] { false, true })
        {
            var wall = Layer("Wall", "brick", 0.25f, null);
            wall.Set("loose_bricks_fall", rests);
            Enter(wall, new Vector3(0f, 1.5f, 0f));
            await UntilCut(wall);
            wall.Live.Break(new UnityEngine.Vector3(-2f, 3f, 0f), UnityEngine.Vector3.zero, 1e-3f);
            var held = wall.Live.Held;
            for (int i = 0; i < held.objects.Length; i++)
                if (held.Holds(i) && frame.HasPoint(Middle(wall, i)) && !hanging.HasPoint(Middle(wall, i))) held.Loosen(i, UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, 1f);
            held.Split(0);
            int hang = StandingIn(wall, hanging).Length, beside = StandingIn(wall, new Rect2(-2f, 0f, 0.7f, 3f)).Length;
            Check(rests ? hang == 0 : hang > 8, $"Loose Bricks Fall {rests}: {hang} hang from above");
            Check(beside > 30, $"what stands beside the hole stays: {beside}");
            wall.QueueFree();
            await Steps(2);
        }
    }

    /// <summary>In a building the brick over a hole comes down when Loose Bricks Fall is on. With it off, and of concrete, it stays as it did.</summary>
    [Test]
    public async Task ABuildingsBrickDoesNotHangEither()
    {
        foreach (var (matter, rests) in new[] { ("brick", false), ("brick", true), ("concrete", true) })
        {
            var house = new RuptureBuilding { Name = "House" };
            var wall = new MeshInstance3D { Name = "Wall", Mesh = new Godot.BoxMesh { Size = new Vector3(6f, 3f, 0.25f) }, Position = new Vector3(0f, 1.5f, 0f), MaterialOverride = grey };
            wall.AddChild(new RuptureElement { Matter = RuptureMatter.Preset(matter), Pieces = 160 });
            house.AddChild(wall);
            house.Set("loose_bricks_fall", rests);
            Stand(house);
            await Steps(3);
            Check(house.StandingShare > 0.999f, "it stands as it was built");
            house.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1f, 0f)), new Vector3(2.4f, 1.2f, 2f));
            await Steps(20);
            float over = Over(house.Live);
            Check(matter == "brick" && rests ? over < 0.25f : over > 0.7f, $"{matter}, Loose Bricks Fall {rests}: {over:0.00} m2 hangs over the hole");
            Check(house.StandingShare > 0.5f, "the rest of the wall stands");
            house.QueueFree();
            await Steps(2);
        }
    }

    // What stands right over a hole 2.4 m wide up to 1.6 m, m2: none of it has anything under it.
    static float Over(Rupture.Baked.BakedBuilding house)
    {
        float over = 0f;
        for (int g = 0; g < house.structure.pieceCount; g++)
        {
            var at = house.pieces.centre[g];
            if (house.pieces.state[g] == Rupture.Baked.PieceState.Standing && at.y > 1.6f && Mathf.Abs(at.x) < 1.2f - (at.y - 1.6f)) over += house.pieces.Baked(g).volume / 0.25f;
        }

        return over;
    }

    /// <summary>Plaster falls where the brick behind it is gone, and nowhere else, whichever of them enters the scene first.</summary>
    [Test]
    public async Task ACoatFallsWithWhatItIsFixedTo()
    {
        foreach (bool coatFirst in new[] { false, true })
        {
            var brick = Layer("Brick", "brick", 0.2f, null);
            var plaster = Layer("Plaster", "concrete", 0.02f, brick);
            if (coatFirst) Enter(plaster, new Vector3(0f, 1.5f, -0.11f));
            Enter(brick, new Vector3(0f, 1.5f, 0f));
            if (!coatFirst) Enter(plaster, new Vector3(0f, 1.5f, -0.11f));
            await UntilCut(brick);
            await UntilCut(plaster);
            Check(plaster.Live.fixedTo == brick.Live, "it knows what it is fixed to");
            brick.Strike(new Vector3(0f, 1.5f, 0.1f), Vector3.Zero, brick.BreakEnergy * 0.15f);
            await Steps(6);
            float hole = AreaGone(brick, 0.2f), bare = AreaGone(plaster, 0.02f);
            Check(hole > 0.8f, $"the brick has a hole of {hole:0.00} m2");
            Check(bare > hole * 0.6f && bare < hole * 1.4f, $"the plaster over it is gone, and no more: {bare:0.00} m2");
            brick.QueueFree();
            plaster.QueueFree();
            await Steps(2);
        }
    }

    /// <summary>A plain wall is parted into tiles, plaster and brick: together as thick as it was, a light blow takes tiles only, and all of it goes back whole.</summary>
    [Test]
    public async Task AWallIsPartedIntoItsLayers()
    {
        var wall = new RuptureLayers { Name = "Wall", Scale = Vector3.One * 2f };
        wall.AddChild(new MeshInstance3D { Name = "Look", Mesh = new Godot.BoxMesh { Size = new Vector3(2f, 1.5f, 0.125f) }, MaterialOverride = grey });
        Enter(wall, new Vector3(0f, 1.5f, 0f));
        var parts = wall.Parts;
        Check(string.Join(" ", parts.Select(part => part.Name)) == "Tiles Plaster Brick", $"its layers: {string.Join(" ", parts.Select(part => part.Name))}");
        foreach (var part in parts) await UntilCut(part);
        Check(wall.IsReady, "it says so when all are cut");
        var thick = parts.Select(part => part.Live.Volume / 12f).ToArray();
        Check(Mathf.Abs(thick[0] - 0.01f) < 1e-3f && Mathf.Abs(thick[1] - 0.02f) < 1e-3f && Mathf.Abs(thick[2] - 0.22f) < 1e-3f, $"as thick as asked: {string.Join(" ", thick.Select(t => $"{t:0.000}"))}");
        Check(parts[0].FixedTo == parts[1] && parts[1].FixedTo == parts[2] && parts[2].FixedTo == null, "each is fixed to the one behind it");
        parts[0].Strike(new Vector3(0f, 1.5f, -0.125f), new Vector3(0f, 0f, 1f), parts[0].BreakEnergy * 0.1f);
        await Steps(6);
        Check(parts[0].IsBroken && !parts[1].IsBroken && !parts[2].IsBroken, "a light blow takes off tiles");
        parts[2].Strike(new Vector3(0f, 1.5f, 0.125f), Vector3.Zero, parts[2].BreakEnergy * 0.15f);
        await Steps(8);
        float hole = AreaGone(parts[2], 0.22f), bare = AreaGone(parts[1], 0.02f);
        Check(hole > 0.5f && bare > hole * 0.5f && bare < hole * 1.6f, $"where {hole:0.00} m2 of brick is gone, {bare:0.00} m2 of plaster is too");
        wall.Restore();
        await Steps(2);
        Check(parts.All(part => !part.IsBroken), "whole again");
        wall.QueueFree();
        await Steps(2);
    }

    /// <summary>The check says what a wall in layers lacks.</summary>
    [Test]
    public static void CheckLooksAtLayers()
    {
        var wall = new RuptureLayers { Name = "Wall", Layers = RuptureLayers.Usual() };
        Check(RuptureChecker.Check(wall).Any(f => f.Message.Contains("no mesh")), "it has no mesh");
        wall.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(2f, 2f, 0.02f) } });
        Check(RuptureChecker.Check(wall).Any(f => f.Message.Contains("not all of them fit")), "it is too thin");
        wall.Free();
    }

    static float AreaGone(RuptureObject one, float thick)
    {
        if (one.Live.Held.objects == null) return 0f;
        return Enumerable.Range(0, one.Live.Held.objects.Length).Where(i => !one.Live.Held.Stands(i)).Sum(i => one.Live.Cutting.arrays[i].volume) / thick;
    }
}
