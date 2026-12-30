using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>Brick houses: a frame of concrete, bays of brick with painted windows, a few walls inside, and a parapet on the roof.</summary>
static class BrickHouse
{
    const int Across = 3, Deep = 2;
    const float Bay = 4f, Storey = 3.2f, High = 3f, Column = 0.35f, Slab = 0.2f, Footing = 0.2f, Wall = 0.25f, Rim = 0.2f, Clear = Bay - Column;       // m
    const float HalfWide = Across * Bay / 2f, HalfDeep = Deep * Bay / 2f;

    // Which bays of each storey have a wall inside.
    static readonly int[][] walls = [[1, 2], [0, 2], [0, 1], [1, 2]];

    /// <summary>The one of four storeys, with a hut on its roof, without its bake.</summary>
    internal static RuptureBuilding Tall()
    {
        var made = Make(4);
        RuptureSamples.Give(made, ("large_to_small", true), ("ragged_break", 0.8f), ("crush_depth", 1.5f), ("landing_crack_reach", 4f));
        Hut(made, Footing + 4 * Storey);
        return made;
    }

    /// <summary>The one of the shooting range. Its walls carry it: whoever shoots them away has it come down.</summary>
    internal static RuptureBuilding Low()
    {
        var made = Make(2);
        RuptureSamples.Give(made, ("large_to_small", true), ("strain", true), ("bending", true), ("safety", 1.5f), ("ragged_break", 0.8f), ("landing_crack_reach", 3f));
        return made;
    }

    static RuptureBuilding Make(int storeys)
    {
        var made = new RuptureBuilding { Name = "House", Inside = RuptureSamples.Look("broken") };
        Concrete(made, "Footing", Vector3.Up * (Footing / 2f), new Vector3(2f * HalfWide + 0.6f, Footing, 2f * HalfDeep + 0.6f));
        for (int storey = 0; storey < storeys; storey++)
        {
            var under = Group(made, $"Storey{storey + 1}", Vector3.Up * (Footing + storey * Storey));
            Frame(under);
            Walls(under, storey);
        }

        Roof(made, Footing + storeys * Storey);
        return made;
    }

    static Node3D Group(Node under, string name, Vector3 at, float turn = 0f)
    {
        var made = new Node3D { Name = name, Position = at, RotationDegrees = new Vector3(0f, turn, 0f) };
        under.AddChild(made);
        return made;
    }

    static void Concrete(Node under, string name, Vector3 at, Vector3 size) => RuptureSamples.Box(under, name, at, size, RuptureSamples.Look("concrete"));

    static void Part(Node under, string name, Vector3 at, Vector3 size, Material look, string matter, Material inside, bool whole = false)
    {
        var element = new RuptureElement { Name = "Element", Matter = RuptureSamples.Matter(matter), Inside = inside, Cut = whole ? RuptureElement.CutMode.KeepWhole : RuptureElement.CutMode.Auto };
        RuptureSamples.Box(under, name, at, size, look).AddChild(element);
    }

    static void Brick(Node under, string name, Vector3 at, Vector3 size) => Part(under, name, at, size, Stock.Surface("brick"), "brick", Stock.Surface("brick_inside"));

    static void Painted(Node under, string name, Vector3 at, Vector3 size, string paint = "frame", bool whole = true) => Part(under, name, at, size, HallLooks.Paint(paint), "timber", Stock.Surface("timber"), whole);

    static float X(int bay) => (bay + 0.5f) * Bay - HalfWide;

    static float Z(int bay) => (bay + 0.5f) * Bay - HalfDeep;

    static void Frame(Node3D under)
    {
        for (int x = 0; x <= Across; x++)
            for (int z = 0; z <= Deep; z++) Concrete(under, $"Column{x}{z}", new Vector3(x * Bay - HalfWide, High / 2f, z * Bay - HalfDeep), new Vector3(Column, High, Column));
        // (The outer slabs reach past the columns, to the face of the building.)
        for (int x = 0; x < Across; x++)
            for (int z = 0; z < Deep; z++)
            {
                float side = x - 1f, front = z == 0 ? -1f : 1f;
                Concrete(under, $"Slab{x}{z}", new Vector3(X(x) + side * Rim / 2f, High + Slab / 2f, Z(z) + front * Rim / 2f), new Vector3(Bay + Mathf.Abs(side) * Rim, Slab, Bay + Rim));
            }
    }

    static void Walls(Node3D under, int storey)
    {
        for (int x = 0; x < Across; x++)
        {
            var front = Group(under, $"Front{x}", new Vector3(X(x), 0f, HalfDeep));
            if (storey == 0 && x == 1) Door(front);
            else Window(front);
            Window(Group(under, $"Back{x}", new Vector3(X(x), 0f, -HalfDeep), 180f));
        }

        foreach (int x in walls[storey]) Part(under, $"Partition{x}", new Vector3(X(x), High / 2f, 0f), new Vector3(Clear, High, 0.12f), RuptureSamples.Look("stone"), "brick", RuptureSamples.Look("stone_inside"));

        for (int z = 0; z < Deep; z++)
        {
            Window(Group(under, $"Left{z}", new Vector3(-HalfWide, 0f, Z(z)), 270f));
            Window(Group(under, $"Right{z}", new Vector3(HalfWide, 0f, Z(z)), 90f));
        }
    }

    // From the middle of a bay's foot; +Z is outside.
    static void Window(Node3D bay)
    {
        Brick(bay, "Below", new Vector3(0f, 0.45f, 0f), new Vector3(Clear, 0.9f, Wall));
        Brick(bay, "Above", new Vector3(0f, 2.815f, 0f), new Vector3(Clear, 0.37f, Wall));
        // (A lintel carries the bricks over the opening.)
        Concrete(bay, "Lintel", new Vector3(0f, 2.54f, 0.01f), new Vector3(2.4f, 0.18f, Wall + 0.02f));
        Concrete(bay, "Sill", new Vector3(0f, 0.94f, 0.06f), new Vector3(1.9f, 0.08f, 0.36f));
        Painted(bay, "FrameTop", new Vector3(0f, 2.415f, 0f), new Vector3(1.9f, 0.07f, 0.1f));
        Painted(bay, "FrameMiddle", new Vector3(0f, 1.68f, 0f), new Vector3(0.07f, 1.4f, 0.1f));
        foreach (var (side, name) in new[] { (-1, "Left"), (1, "Right") })
        {
            Brick(bay, $"Beside{name}", new Vector3(side * 1.5125f, 2.54f, 0f), new Vector3(0.625f, 0.18f, Wall));
            Brick(bay, $"Pier{name}", new Vector3(side * 1.3875f, 1.675f, 0f), new Vector3(0.875f, 1.55f, Wall));
            Painted(bay, $"Frame{name}", new Vector3(side * 0.915f, 1.68f, 0f), new Vector3(0.07f, 1.4f, 0.1f));
            Part(bay, $"Pane{name}", new Vector3(side * 0.4575f, 1.68f, 0f), new Vector3(0.845f, 1.4f, 0.02f), HallLooks.Paint("pane"), "glass", RuptureSamples.Look("glass"));
        }
    }

    static void Door(Node3D bay)
    {
        foreach (var (side, name) in new[] { (-1, "Left"), (1, "Right") }) Brick(bay, $"Pier{name}", new Vector3(side * 1.2375f, 1.15f, 0f), new Vector3(1.175f, 2.3f, Wall));
        Brick(bay, "Above", new Vector3(0f, 2.65f, 0f), new Vector3(Clear, 0.7f, Wall));
        Painted(bay, "Door", new Vector3(0f, 1.15f, -0.03f), new Vector3(1.3f, 2.3f, 0.06f), "door", false);
        Concrete(bay, "Canopy", new Vector3(0f, 2.4f, 0.55f), new Vector3(1.9f, 0.12f, 0.85f));
    }

    static void Hut(Node under, float top)
    {
        var hut = Group(under, "Hut", new Vector3(-2f, top, -1.6f));
        foreach (int side in new[] { -1, 1 })
        {
            Brick(hut, $"Long{side}", new Vector3(0f, 1.1f, side), new Vector3(2.6f, 2.2f, Wall));
            Brick(hut, $"Short{side}", new Vector3(side * 1.175f, 1.1f, 0f), new Vector3(Wall, 2.2f, 1.75f));
        }

        Concrete(hut, "Lid", new Vector3(0f, 2.29f, 0f), new Vector3(3f, 0.18f, 2.7f));
    }

    // A parapet with a coping all round.
    static void Roof(Node under, float top)
    {
        var roof = Group(under, "Roof", Vector3.Up * top);
        for (int x = 0; x < Across; x++)
            foreach (int side in new[] { -1, 1 })
            {
                var at = new Vector3(X(x), 0f, side * (HalfDeep + 0.05f));
                Brick(roof, $"Parapet{side}{x}", at + Vector3.Up * 0.3f, new Vector3(Bay, 0.6f, Wall));
                Concrete(roof, $"Cap{side}{x}", at + Vector3.Up * 0.64f, new Vector3(Bay, 0.08f, 0.36f));
            }

        for (int z = 0; z < Deep; z++)
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (HalfWide + 0.05f), inward = z == 0 ? 1f : -1f;
                Brick(roof, $"Side{side}{z}", new Vector3(x, 0.3f, Z(z) + inward * 0.0375f), new Vector3(Wall, 0.6f, Bay - 0.075f));
                Concrete(roof, $"Coping{side}{z}", new Vector3(x, 0.64f, Z(z) + inward * 0.065f), new Vector3(0.36f, 0.08f, Bay - 0.13f));
            }
    }
}
