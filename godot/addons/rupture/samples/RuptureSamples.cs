using System.Collections.Generic;
using Godot;

namespace Rupture.Samples;

/// <summary>
/// Ready-made things to break, to try Rupture with: a small building, a tower, a stone column and a pane of glass. The Rupture menu above
/// the 3D view puts them in a scene; a game can make them too. A building still has to be baked: press Bake, or call <see cref="RuptureBuilding.BakeParts()"/>.
/// </summary>
public static class RuptureSamples
{
    static readonly Dictionary<string, Material> looks = new();

    // Height, radius and outline (0 round, 1 square, 2 fluted) of the column, from the middle of its foot, up its outside and back to its axis.
    static readonly Vector3[] column =
    {
        new(0f, 0f, 1f), new(0f, 0.55f, 1f), new(0.22f, 0.55f, 1f),                                                             // plinth
        new(0.22f, 0.50f, 0f), new(0.245f, 0.515f, 0f), new(0.27f, 0.52f, 0f), new(0.295f, 0.515f, 0f), new(0.32f, 0.50f, 0f),   // the ring on it
        new(0.32f, 0.46f, 0f), new(0.40f, 0.46f, 0f),
        new(0.40f, 0.42f, 2f), new(1.5f, 0.415f, 2f), new(2.5f, 0.395f, 2f), new(3.45f, 0.36f, 2f),                             // shaft
        new(3.45f, 0.38f, 0f), new(3.52f, 0.40f, 0f), new(3.60f, 0.46f, 0f), new(3.68f, 0.52f, 0f),                             // capital
        new(3.68f, 0.58f, 1f), new(3.85f, 0.58f, 1f), new(3.85f, 0f, 1f),
    };

    /// <summary>A small building: a floor, walls and a window on every storey, under a flat roof.</summary>
    /// <param name="storeys">How many storeys it has: three for a small building, ten or so for a tower.</param>
    /// <returns>It, not baked yet.</returns>
    public static RuptureBuilding Building(int storeys = 3) => new SampleBuilding(storeys).Make();

    /// <summary>
    /// A tower to bring down: a concrete frame of columns and floor plates, with a wall panel and a pane of glass in every bay. It is made of
    /// many parts no larger than a bay, as a building should be for a collapse that looks right.
    /// </summary>
    /// <param name="storeys">How many storeys it has.</param>
    /// <param name="baysWide">How many bays of 3 m it is wide.</param>
    /// <param name="baysDeep">How many bays of 3 m it is deep.</param>
    /// <returns>It, not baked yet.</returns>
    public static RuptureBuilding Tower(int storeys = 12, int baysWide = 4, int baysDeep = 3) => new SampleTower(storeys, baysWide, baysDeep).Make();

    /// <summary>A fluted stone column on a square plinth. It breaks into small pieces in its slender shaft and big ones in its plinth and capital.</summary>
    /// <returns>It, with its foot at its own origin.</returns>
    public static RuptureObject Column()
    {
        var made = new RuptureObject { Name = "SampleColumn", Matter = Matter("concrete"), Inside = Look("stone_inside") };
        Give(made, ("pieces", 150), ("own_style", true), ("pattern", (int)FracturePattern.Thickness), ("focus", new Vector3(0f, 2.6f, 0.3f)), ("focus_size", 0.35f));
        made.AddChild(Drawn("Column", Vector3.Zero, new Turned { Profile = column, Around = 80, Material = Look("stone") }));
        return made;
    }

    /// <summary>A pane of glass of 2 by 2.5 m that breaks in a web of rings and rays round where it is hit.</summary>
    /// <returns>It, with the middle of its foot at its own origin.</returns>
    public static RuptureObject Glass()
    {
        var size = new Vector3(2f, 2.5f, 0.012f);
        var made = new RuptureObject { Name = "SampleGlass", Matter = Matter("glass") };
        Give(made, ("own_style", true), ("pattern", (int)FracturePattern.Radial), ("axis_mode", (int)AxisMode.Thinnest), ("rings", 7), ("rays", 18));
        made.AddChild(Drawn("Pane", Vector3.Up * (size.Y * 0.5f), new RealBox { Size = size, Material = Look("glass") }));
        return made;
    }

    /// <summary>Something that shows a mesh.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="at">Where it is put.</param>
    /// <param name="mesh">What it shows.</param>
    internal static MeshInstance3D Drawn(string name, Vector3 at, Mesh mesh)
    {
        var made = new MeshInstance3D { Name = name, Position = at, Mesh = mesh };
        // (Until the node has it, only this method holds a mesh that is written in C#: collected on the way, it would be drawn as nothing.)
        System.GC.KeepAlive(mesh);
        return made;
    }

    /// <summary>Sets settings by their names in the inspector.</summary>
    internal static void Give(Node to, params (string Name, Variant Value)[] settings)
    {
        foreach (var (name, value) in settings) to.Set(name, value);
    }

    /// <summary>One of the looks that come with Rupture: concrete, stone, broken, glass, steel, paint.</summary>
    internal static Material Look(string name)
    {
        if (!looks.TryGetValue(name, out var look) || !GodotObject.IsInstanceValid(look)) looks[name] = look = GD.Load<Material>($"{Looks.Addon}samples/looks/{name}.tres");
        return look;
    }

    /// <summary>One of the materials that come with Rupture: what a thing is made of.</summary>
    internal static RuptureMatter Matter(string name) => RuptureMatter.Preset(name);

    /// <summary>A part of a building: a box with a look, whose texture goes on from its neighbour's.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="name">Its name.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="size">m.</param>
    /// <param name="look">Its material.</param>
    internal static MeshInstance3D Box(Node under, string name, Vector3 at, Vector3 size, Material look)
    {
        var made = Drawn(name, at, new RealBox { Size = size, From = at, Material = look });
        under.AddChild(made);
        return made;
    }

    /// <summary>Says that a part of a building is of glass.</summary>
    internal static void OfGlass(MeshInstance3D pane) => pane.AddChild(new RuptureElement { Name = "Element", Matter = Matter("glass"), Inside = Look("glass") });
}
