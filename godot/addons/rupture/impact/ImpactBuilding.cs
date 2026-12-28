using System;
using System.Collections.Generic;
using Rupture.Bake;
using Rupture.Baked;

namespace Rupture.Editor;

/// <summary>The building of an <see cref="ImpactPlan"/>, with its parts read for as long as its size is worked out.</summary>
sealed class ImpactBuilding : IDisposable
{
    readonly RuptureBuilding building;
    readonly BuildingParts parts;

    ImpactBuilding(RuptureBuilding building)
    {
        this.building = building;
        parts = new BuildingParts(building);
    }

    /// <summary>Its parts.</summary>
    internal List<BakeElement> Elements => parts.Elements;

    /// <summary>What was baked from the parts as they are now, or null.</summary>
    internal BakedStructure Baked => building.Structure is { Data.Length: > 0 } baked && !RuptureChecker.IsOutOfDate(building) ? baked.Read() : null;

    /// <summary>What it is made of where nothing else is said.</summary>
    internal RuptureMaterial Material => parts.Own.Named();

    /// <summary>About how heavy its pieces are, kg.</summary>
    internal float PieceMass => building.PieceMass;

    /// <summary>The most pieces one part is cut into.</summary>
    internal int MaxPieces => building.MaxPieces;

    /// <summary>Into how many parts a pane of glass is cut at least.</summary>
    internal int GlassPieces => building.GlassPieces;

    /// <summary>Reads a building.</summary>
    /// <param name="building">The building, or null.</param>
    /// <returns>It, or null if there is none.</returns>
    internal static ImpactBuilding Of(RuptureBuilding building) => building == null ? null : new ImpactBuilding(building);

    /// <summary>What was read of it goes.</summary>
    public void Dispose()
    {
        foreach (var part in parts.Elements) UnityEngine.Object.Destroy(part.mesh);
    }
}
