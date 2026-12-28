using Godot;
using Rupture.Samples;

namespace Rupture.Demo;

/// <summary>Writes the buildings that come with Rupture as scenes of their own, baked, for the demos to stand up: demo/kit/sample_*.tscn.</summary>
static class SampleScenes
{
    /// <summary>Makes, bakes and saves them all.</summary>
    internal static void Write()
    {
        Save(RuptureSamples.Building(), "sample_building", true);
        Save(Domino(), "sample_domino", true);
        Save(RuptureSamples.Tower(), "sample_tower", false);
        Save(House(), "sample_house", true);
        foreach (var (name, storeys) in new[] { ("low", 2), ("middling", 5), ("tall", 11) }) Save(Shaken(storeys), $"sample_{name}", storeys < 11);
        Pack(MastMesh.Swaying(), "mast");
    }

    // It stays in one part as it goes over, until it lies.
    static RuptureBuilding Domino()
    {
        var tower = RuptureSamples.Tower(7, 1, 1);
        RuptureSamples.Give(tower, ("topple_landing", 10f), ("crush_above", 5f), ("landing_crack_reach", 0f), ("ragged_break", 0.6f), ("topple_tilt", 2f), ("topple_turn", 0.02f), ("break_speed", 2f));
        return tower;
    }

    // Of a street that a wave goes through: with brick walls, and what is left of them carries the rest or does not.
    static RuptureBuilding House()
    {
        var house = RuptureSamples.Building();
        foreach (var storey in house.GetChildren())
            foreach (var part in storey.GetChildren())
                if (part.Name != "Floor" && part.Name != "Window") part.AddChild(new RuptureElement { Name = "Element", Matter = RuptureSamples.Matter("brick") });
        RuptureSamples.Give(house, ("strain", true), ("safety", 2.5f));
        return house;
    }

    // Of the earthquake: its loads decide what falls.
    static RuptureBuilding Shaken(int storeys)
    {
        var tower = RuptureSamples.Tower(storeys, 2, 2);
        RuptureSamples.Give(tower, ("strain", true), ("bending", true), ("safety", 3f));
        return tower;
    }

    // (A bake too large to keep beside its scene is made as the demo starts.)
    static void Save(RuptureBuilding building, string name, bool baked)
    {
        if (baked)
        {
            string to = $"res://demo/kit/{name}_baked.res";
            var bake = building.BakeParts();
            ResourceSaver.Save(bake, to, ResourceSaver.SaverFlags.Compress);
            bake.TakeOverPath(to);
            GD.Print($"{to}: {bake.Summary}");
        }

        Pack(building, name);
    }

    static void Pack(Node of, string name)
    {
        Own(of, of);
        var scene = new PackedScene();
        scene.Pack(of);
        GD.Print($"{name}: {ResourceSaver.Save(scene, $"res://demo/kit/{name}.tscn")}");
        of.Free();
    }

    static void Own(Node under, Node root)
    {
        foreach (var child in under.GetChildren())
        {
            child.Owner = root;
            Own(child, root);
        }
    }
}
