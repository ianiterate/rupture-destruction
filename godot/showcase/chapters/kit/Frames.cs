using System;
using System.Collections.Generic;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>
/// The buildings that are made for the showcase, and their bakes. A bake is a file, as in any project; tools/godot-bake.sh showcase writes them.
/// </summary>
static class Frames
{
    const string Folder = "res://showcase/chapters/baked/";
    const int Across = 3, Deep = 2, Storeys = 3;
    const float Bay = 4.6f, High = 2.7f, Column = 0.36f, Beam = 0.4f, Slab = 0.2f, Rim = 0.4f, Footing = 0.2f;      // m

    static readonly Dictionary<string, RuptureStructure> bakes = new();

    /// <summary>All of them: the name of the file, and what makes it.</summary>
    internal static readonly IReadOnlyDictionary<string, Func<RuptureBuilding>> All = new Dictionary<string, Func<RuptureBuilding>> { ["frame"] = Open, ["tower"] = Tower, ["slim"] = Slim, ["low"] = () => Shaken("Low", 2), ["high"] = () => Shaken("High", 6), ["range"] = BrickHouse.Low, ["house"] = BrickHouse.Tall };

    /// <summary>Half as wide and half as deep as the open frame is, from the middle of a corner column.</summary>
    internal static Vector3 Corner => new(Across * Bay / 2f, 0f, Deep * Bay / 2f);

    /// <summary>How far apart its columns stand, m.</summary>
    internal static float Apart => Bay;

    /// <summary>Where the bake of one is.</summary>
    /// <param name="name">Its name.</param>
    internal static string PathOf(string name) => $"{Folder}{name}.res";

    /// <summary>Makes one, with its bake.</summary>
    /// <param name="name">Its name.</param>
    internal static RuptureBuilding Make(string name)
    {
        var made = All[name]();
        if (BakeOf(name) is { } bake) made.Structure = bake;
        else GD.PushWarning($"{PathOf(name)} is not there: run tools/godot-bake.sh showcase");
        return made;
    }

    /// <summary>The bake of one, or null if there is none.</summary>
    /// <param name="name">Its name.</param>
    internal static RuptureStructure BakeOf(string name)
    {
        // (Kept, once it is loaded: Godot 4.8 can trip over a resource whose class is written in C# that is loaded again and again, "Handle is not initialized".)
        if (!bakes.TryGetValue(name, out var bake) && ResourceLoader.Exists(PathOf(name))) bakes[name] = bake = GD.Load<RuptureStructure>(PathOf(name));
        return bake;
    }

    // Columns, beams and floors, open on all sides, with what each carries drawn over it.
    static RuptureBuilding Open()
    {
        var made = new RuptureBuilding { Name = "Frame", Inside = RuptureSamples.Look("broken"), ShowLoads = true };
        RuptureSamples.Give(made, ("strain", true), ("bending", true), ("safety", 2f), ("ragged_break", 0.8f), ("landing_crack_reach", 4f));
        var look = RuptureSamples.Look("concrete");
        var half = Corner;
        RuptureSamples.Box(made, "Footing", Vector3.Up * (Footing / 2f), new Vector3(2f * half.X + 1f, Footing, 2f * half.Z + 1f), look);
        for (int storey = 0; storey < Storeys; storey++)
        {
            var under = new Node3D { Name = $"Storey{storey + 1}" };
            made.AddChild(under);
            float foot = Footing + storey * (High + Beam + Slab);
            for (int z = 0; z <= Deep; z++)
            {
                for (int x = 0; x <= Across; x++) RuptureSamples.Box(under, $"Column{x}{z}", new Vector3(x * Bay - half.X, foot + High / 2f, z * Bay - half.Z), new Vector3(Column, High, Column), look);
                for (int x = 0; x < Across; x++)
                {
                    var (at, length) = Between(x, Across, Column / 2f);
                    RuptureSamples.Box(under, $"Beam{x}{z}", new Vector3(at, foot + High + Beam / 2f, z * Bay - half.Z), new Vector3(length, Beam, Column), look);
                }
            }

            for (int x = 0; x < Across; x++)
                for (int z = 0; z < Deep; z++)
                {
                    var ((atX, wide), (atZ, deep)) = (Between(x, Across, Rim), Between(z, Deep, Rim));
                    RuptureSamples.Box(under, $"Floor{x}{z}", new Vector3(atX, foot + High + Beam + Slab / 2f, atZ), new Vector3(wide, Slab, deep), look);
                }
        }

        return made;
    }

    // From one line of the grid to the next, and beyond it by the rim at the outside.
    static (float Middle, float Length) Between(int bay, int bays, float rim)
    {
        float from = bay * Bay - bays * Bay / 2f - (bay == 0 ? rim : 0f), to = (bay + 1) * Bay - bays * Bay / 2f + (bay == bays - 1 ? rim : 0f);
        return ((from + to) / 2f, to - from);
    }

    // Tall on a small foot: when it is struck out at one side it goes over, onto the next.
    static RuptureBuilding Slim()
    {
        var made = RuptureSamples.Tower(5, 1, 1);
        made.Name = "Slim";
        RuptureSamples.Give(made, ("topple_tilt", 2f), ("topple_turn", 0.02f), ("break_speed", 2f), ("landing_crack_reach", 0f), ("ragged_break", 0.5f));
        return made;
    }

    // One that follows its loads: the ground shakes, and what is asked for too much goes.
    static RuptureBuilding Shaken(string name, int storeys)
    {
        var made = RuptureSamples.Tower(storeys, 2, 2);
        made.Name = name;
        RuptureSamples.Give(made, ("large_to_small", true), ("strain", true), ("bending", true), ("safety", 1.6f), ("landing_crack_reach", 3f));
        return made;
    }

    static RuptureBuilding Tower()
    {
        var made = RuptureSamples.Tower(5, 4, 3);
        made.Name = "Tower";
        RuptureSamples.Give(made, ("rubble_breaks", true));     // (as often as it is hit: on as it is baked)
        return made;
    }
}
