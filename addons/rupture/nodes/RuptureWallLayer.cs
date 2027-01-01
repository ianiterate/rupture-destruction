using Godot;

namespace Rupture;

/// <summary>One layer of a wall with <see cref="RuptureLayers"/>: tiles, plaster, brick. Its resource name is what it is called in the scene.</summary>
[Tool]
[GlobalClass]
public partial class RuptureWallLayer : Resource
{
    /// <summary>Initializes a new instance of the <see cref="RuptureWallLayer"/> class.</summary>
    public RuptureWallLayer() => Kept.Add(this);

    /// <summary>What it is made of: how heavy and tough it is, and how it breaks. Empty: as concrete.</summary>
    [Export] public RuptureMatter Matter { get; set; }

    /// <summary>How thick it is, m. 0: all that the other layers leave of the wall. One layer is that: the one that carries the others.</summary>
    [Export(PropertyHint.Range, "0,1,0.001,or_greater")] public float Thickness { get; set; } = 0.02f;

    /// <summary>What it is drawn in, its texture laid in metres. Empty: the wall's own look, as the wall wears it.</summary>
    [Export] public Material Surface { get; set; }

    /// <summary>What its broken faces are drawn in. Empty: as its surface, and without one a rough grey.</summary>
    [Export] public Material Inside { get; set; }

    /// <summary>How many pieces it breaks into.</summary>
    [Export(PropertyHint.Range, "2,2000,1,or_greater")] public int Pieces { get; set; } = 200;

    /// <summary>How many times its matter's own breaking energy it takes. Below 1 it breaks more easily.</summary>
    [Export(PropertyHint.Range, "0,10,0.05,or_greater")] public float Toughness { get; set; } = 1f;

    /// <summary>Where its joints are: how large its bricks or tiles are and how they are laid. Empty: a layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm, and any other in the pattern of its matter.</summary>
    [Export] public RuptureBricks Joints { get; set; }
}
