using Godot;

namespace Rupture;

/// <summary>Put it under a MeshInstance3D of a RuptureBuilding to say something about that one part.</summary>
[Tool]
[GlobalClass]
public partial class RuptureElement : Node
{
    /// <summary>How a part is cut.</summary>
    public enum CutMode
    {
        /// <summary>By what it is made of: steel stays whole, everything else is cut.</summary>
        Auto,
        /// <summary>Cut, whatever it is made of.</summary>
        Cut,
        /// <summary>Kept in one piece.</summary>
        KeepWhole,
    }

    /// <summary>What it is made of. Empty: what the building is made of.</summary>
    [Export] public RuptureMatter Matter { get; set; }

    /// <summary>Drawn on the faces that breaking opens. Empty: the building's own.</summary>
    [Export] public Material Inside { get; set; }

    /// <summary>It is part of the foundation: it never falls for want of support.</summary>
    [Export] public bool Foundation { get; set; }

    /// <summary>How it is cut.</summary>
    [Export] public CutMode Cut { get; set; }

    /// <summary>How many pieces it is cut into. 0: by its weight.</summary>
    [Export] public int Pieces { get; set; }

    /// <summary>It is no part of the building: it is not baked and does not break.</summary>
    [Export] public bool Ignore { get; set; }

    /// <inheritdoc />
    public override string[] _GetConfigurationWarnings() => RuptureChecker.About(this);
}
