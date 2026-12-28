using System;
using Godot;
using static Rupture.Samples.RuptureSamples;

namespace Rupture.Samples;

/// <summary>Puts up the small building of <see cref="RuptureSamples.Building"/>.</summary>
sealed class SampleBuilding
{
    const float Wide = 9f, Deep = 6f, High = 3f, Wall = 0.25f, Slab = 0.25f, Pane = 0.03f, Window = 3f;

    readonly int storeys;
    readonly Material concrete = Look("concrete"), stone = Look("stone"), glass = Look("glass");

    /// <summary>Initializes a new instance of the <see cref="SampleBuilding"/> class.</summary>
    internal SampleBuilding(int storeys) => this.storeys = Math.Max(1, storeys);

    internal RuptureBuilding Make()
    {
        var made = new RuptureBuilding { Name = "SampleBuilding", Inside = Look("broken") };
        for (int f = 0; f < storeys; f++)
        {
            var storey = new Node3D { Name = $"Storey{f + 1}" };
            made.AddChild(storey);
            PutUp(storey, f * (High + Slab));
        }

        Box(made, "Roof", new Vector3(0f, storeys * (High + Slab) + Slab / 2f, 0f), new Vector3(Wide, Slab, Deep), concrete);
        return made;
    }

    void PutUp(Node storey, float foot)
    {
        float middle = foot + Slab + High / 2f, side = (Wide - Wall) / 2f, front = (Deep - Wall) / 2f, pier = (Wide - Window) / 2f;
        Box(storey, "Floor", new Vector3(0f, foot + Slab / 2f, 0f), new Vector3(Wide, Slab, Deep), concrete);
        Box(storey, "Back", new Vector3(0f, middle, -front), new Vector3(Wide, High, Wall), stone);
        Box(storey, "Left", new Vector3(-side, middle, 0f), new Vector3(Wall, High, Deep - 2f * Wall), stone);
        Box(storey, "Right", new Vector3(side, middle, 0f), new Vector3(Wall, High, Deep - 2f * Wall), stone);
        Box(storey, "FrontLeft", new Vector3(-(Wide - pier) / 2f, middle, front), new Vector3(pier, High, Wall), stone);
        Box(storey, "FrontRight", new Vector3((Wide - pier) / 2f, middle, front), new Vector3(pier, High, Wall), stone);
        OfGlass(Box(storey, "Window", new Vector3(0f, middle, front), new Vector3(Window, High, Pane), glass));
    }
}
