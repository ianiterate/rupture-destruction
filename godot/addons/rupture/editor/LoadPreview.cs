#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>The loads of a building before the game plays, worked out on a stand-in that is never in the scene, and drawn over the building.</summary>
sealed class LoadPreview : IDisposable
{
    readonly RuptureBuilding building;
    readonly LoadsView view;

    LoadPreview(RuptureBuilding building, LoadTrial trial)
    {
        this.building = building;
        Trial = trial;
        view = new LoadsView(building);
        view.Show(trial);
    }

    /// <summary>What was tried, and what came of it.</summary>
    internal LoadTrial Trial { get; }

    /// <summary>The loads of a building as it is set now. Null: it is not baked, or does not follow its loads.</summary>
    /// <param name="building">The building.</param>
    /// <param name="gone">Elements that are taken away from the start.</param>
    internal static LoadPreview Of(RuptureBuilding building, IEnumerable<int> gone)
    {
        if (!building.Asks<Baked.BakedBuilding>().strain || building.Sample() is not { } copy) return null;
        return new LoadPreview(building, new LoadTrial(copy, gone));
    }

    /// <summary>Takes the part away that a ray meets first, or puts it back.</summary>
    /// <param name="from">Where the ray starts, in the world.</param>
    /// <param name="way">Its direction.</param>
    /// <returns>Whether it met one.</returns>
    internal bool Toggle(Vector3 from, Vector3 way)
    {
        var to = building.GlobalTransform.AffineInverse();
        int hit = Trial.Under(new UnityEngine.Ray(UnityEngine.Vector3.From(to * from), UnityEngine.Vector3.From(to.Basis * way)));
        if (hit < 0) return false;
        Trial.Toggle(hit);
        view.Show(Trial);
        return true;
    }

    /// <summary>Puts everything back.</summary>
    internal void Whole()
    {
        Trial.Whole();
        view.Show(Trial);
    }

    /// <summary>The building is seen again as it is.</summary>
    public void Dispose()
    {
        view.Dispose();
        var copy = Trial.Copy;
        Trial.Dispose();
        if (copy) UnityEngine.Object.DestroyImmediate(copy.gameObject);
    }
}
#endif
