using Godot;

namespace Rupture;

/// <summary>What the fix of a finding can do to a scene. The editor does it so that it can be undone.</summary>
interface IFixes
{
    /// <summary>Gives a setting another value.</summary>
    void Set(Node of, StringName setting, Variant value);

    /// <summary>Puts a new node in the scene.</summary>
    void Put(Node under, Node made);

    /// <summary>Bakes a building and keeps the bake.</summary>
    void Bake(RuptureBuilding building);

    /// <summary>Cuts an object and keeps the cut.</summary>
    void SaveCut(RuptureObject one);
}
