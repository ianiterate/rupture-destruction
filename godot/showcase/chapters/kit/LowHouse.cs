using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>The brick house of the shooting range: two storeys of the kit that the house of the plain demos is built from. Its walls carry it: whoever shoots them away has it come down.</summary>
static class LowHouse
{
    const int Storeys = 2, Across = 3, Deep = 2;
    const float Bay = 4f, Storey = 3.2f, High = 3f, Column = 0.35f, Slab = 0.2f, Footing = 0.2f, Wall = 0.25f, Rim = 0.2f;       // m
    const float HalfWide = Across * Bay / 2f, HalfDeep = Deep * Bay / 2f;

    /// <summary>Makes it, without its bake.</summary>
    internal static RuptureBuilding Make()
    {
        var made = new RuptureBuilding { Name = "House", Inside = RuptureSamples.Look("broken") };
        RuptureSamples.Give(made, ("large_to_small", true), ("strain", true), ("bending", true), ("safety", 1.5f), ("ragged_break", 0.8f), ("landing_crack_reach", 3f));
        Concrete(made, "Footing", Vector3.Up * (Footing / 2f), new Vector3(2f * HalfWide + 0.6f, Footing, 2f * HalfDeep + 0.6f));
        for (int storey = 0; storey < Storeys; storey++)
        {
            var under = new Node3D { Name = $"Storey{storey + 1}", Position = Vector3.Up * (Footing + storey * Storey) };
            made.AddChild(under);
            Frame(under);
            Walls(under, storey);
        }

        Roof(made, Footing + Storeys * Storey);
        return made;
    }

    static void Concrete(Node under, string name, Vector3 at, Vector3 size) => RuptureSamples.Box(under, name, at, size, RuptureSamples.Look("concrete"));

    static void Place(Node under, string name, string part, Vector3 at, float turn = 0f)
    {
        var made = GD.Load<PackedScene>($"res://demo/kit/{part}.tscn").Instantiate<Node3D>();
        (made.Name, made.Position, made.RotationDegrees) = (name, at, new Vector3(0f, turn, 0f));
        under.AddChild(made);
    }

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
            Place(under, $"Front{x}", storey == 0 && x == 1 ? "door_bay" : "window_bay", new Vector3(X(x), 0f, HalfDeep));
            Place(under, $"Back{x}", "window_bay", new Vector3(X(x), 0f, -HalfDeep), 180f);
            if (x != storey) Place(under, $"Partition{x}", "partition", new Vector3(X(x), 0f, 0f));
        }

        for (int z = 0; z < Deep; z++)
        {
            Place(under, $"Left{z}", "window_bay", new Vector3(-HalfWide, 0f, Z(z)), 270f);
            Place(under, $"Right{z}", "window_bay", new Vector3(HalfWide, 0f, Z(z)), 90f);
        }
    }

    // A parapet with a coping all round.
    static void Roof(Node under, float top)
    {
        var roof = new Node3D { Name = "Roof", Position = Vector3.Up * top };
        under.AddChild(roof);
        for (int x = 0; x < Across; x++)
        {
            Place(roof, $"Front{x}", "roof_edge", new Vector3(X(x), 0f, HalfDeep + 0.05f));
            Place(roof, $"Back{x}", "roof_edge", new Vector3(X(x), 0f, -HalfDeep - 0.05f), 180f);
        }

        for (int z = 0; z < Deep; z++)
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (HalfWide + 0.05f), inward = z == 0 ? 1f : -1f;
                var wall = RuptureSamples.Box(roof, $"Side{side}{z}", new Vector3(x, 0.3f, Z(z) + inward * 0.0375f), new Vector3(Wall, 0.6f, Bay - 0.075f), Stock.Surface("brick"));
                wall.AddChild(new RuptureElement { Name = "Element", Matter = RuptureSamples.Matter("brick"), Inside = Stock.Surface("brick_inside") });
                Concrete(roof, $"Coping{side}{z}", new Vector3(x, 0.64f, Z(z) + inward * 0.065f), new Vector3(0.36f, 0.08f, Bay - 0.13f));
            }
    }
}
