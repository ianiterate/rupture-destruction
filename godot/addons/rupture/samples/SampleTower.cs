using System;
using Godot;
using static Rupture.Samples.RuptureSamples;

namespace Rupture.Samples;

/// <summary>Puts up the tower of <see cref="RuptureSamples.Tower"/>, a storey at a time.</summary>
sealed class SampleTower
{
    const float Bay = 3f, Storey = 3.2f, Slab = 0.25f, Column = 0.4f, Panel = 0.12f, Sill = 0.9f, Pane = 0.03f;
    const float Clear = Storey - Slab;      // between two floors

    readonly int storeys, wide, deep;       // (bays)
    readonly Material concrete = Look("concrete"), stone = Look("stone"), glass = Look("tower_glass");

    /// <summary>Initializes a new instance of the <see cref="SampleTower"/> class.</summary>
    internal SampleTower(int storeys, int wide, int deep)
    {
        this.storeys = Math.Max(1, storeys);
        this.wide = Math.Max(1, wide);
        this.deep = Math.Max(1, deep);
    }

    internal RuptureBuilding Make()
    {
        // It carries little more than its own load, as a tower on a few columns does, and its small loose pieces crumble to rubble.
        var made = new RuptureBuilding { Name = "SampleTower", Inside = Look("broken"), PieceMass = 300f };
        // (It comes down storey by storey, rather than in upright slices, and what breaks of it has a rough edge.)
        Give(made, ("landing_crack_reach", 6f), ("ragged_break", 0.8f));
        Give(made, ("debris_below", 150f), ("safety", 1.15f));
        LandHeavily(made);
        for (int f = 0; f < storeys; f++)
        {
            var storey = new Node3D { Name = $"Storey{f + 1}" };
            made.AddChild(storey);
            Floor(storey, f * Storey);
            Frame(storey, f * Storey);
            Walls(storey, f * Storey);
        }

        var roof = new Node3D { Name = "Roof" };
        made.AddChild(roof);
        Floor(roof, storeys * Storey);
        return made;
    }

    // Four storeys that come down weigh hundreds of tonnes on a few thin columns: they cannot roll off in one piece. So what is cut off splits
    // wherever it lands, however far it leans, and the underside of every part of it is crushed until nothing taller than a storey is left.
    // (What still leans creaking on the rubble counts as at rest, so it lets go of its joints and comes down.)
    static void LandHeavily(RuptureBuilding made)
        => Give(made, ("topple_landing", 0f), ("break_speed", 1f), ("break_reach", 0.6f), ("split_above", 1.5f), ("crush_above", 2.5f), ("crush_depth", 1f), ("crunch", 90),
            ("shed_above", 1.5f), ("shed_rate", 16f), ("still_speed", 0.5f));

    // One plate for each bay, so it breaks along the grid.
    void Floor(Node storey, float height)
    {
        for (int x = 0; x < wide; x++)
            for (int z = 0; z < deep; z++)
            {
                var (atX, sizeX) = Plate(x, wide);
                var (atZ, sizeZ) = Plate(z, deep);
                Box(storey, $"Floor{x}{z}", new Vector3(atX, height + Slab / 2f, atZ), new Vector3(sizeX, Slab, sizeZ), concrete);
            }
    }

    // A column at every point of the grid.
    void Frame(Node storey, float height)
    {
        for (int x = 0; x <= wide; x++)
            for (int z = 0; z <= deep; z++)
                Box(storey, $"Column{x}{z}", new Vector3(Line(x, wide), height + Slab + Clear / 2f, Line(z, deep)), new Vector3(Column, Clear, Column), concrete);
    }

    // In every bay of the outside a panel below and a pane above, between the columns.
    void Walls(Node storey, float height)
    {
        float foot = height + Slab, acrossX = (Across(wide) - Panel) / 2f, acrossZ = (Across(deep) - Panel) / 2f;
        for (int x = 0; x < wide; x++)
        {
            WallBay(storey, $"Front{x}", new Vector3(Line(x, wide) + Bay / 2f, foot, acrossZ), false);
            WallBay(storey, $"Back{x}", new Vector3(Line(x, wide) + Bay / 2f, foot, -acrossZ), false);
        }

        for (int z = 0; z < deep; z++)
        {
            WallBay(storey, $"Left{z}", new Vector3(-acrossX, foot, Line(z, deep) + Bay / 2f), true);
            WallBay(storey, $"Right{z}", new Vector3(acrossX, foot, Line(z, deep) + Bay / 2f), true);
        }
    }

    // A panel from the floor to the sill, and a pane from the sill to the floor above.
    void WallBay(Node storey, string name, Vector3 foot, bool alongZ)
    {
        Box(storey, $"Panel{name}", foot + Vector3.Up * (Sill / 2f), Size(Sill, Panel), stone);
        OfGlass(Box(storey, $"Window{name}", foot + Vector3.Up * ((Sill + Clear) / 2f), Size(Clear - Sill, Pane), glass));

        Vector3 Size(float high, float thick) => alongZ ? new Vector3(thick, high, Bay - Column) : new Vector3(Bay - Column, high, thick);
    }

    // How far that many bays reach, outer columns and all.
    static float Across(int bays) => bays * Bay + Column;

    // Where a line of the grid stands, measured from the middle.
    static float Line(int i, int bays) => (i - bays / 2f) * Bay;

    // Where a floor plate has its middle and how far it reaches, one way: those at the rim cover the outer columns too.
    static (float Middle, float Size) Plate(int i, int bays)
    {
        float size = Bay + (i == 0 ? Column / 2f : 0f) + (i == bays - 1 ? Column / 2f : 0f);
        return (-Across(bays) / 2f + (i == 0 ? 0f : Column / 2f + i * Bay) + size / 2f, size);
    }
}
