using Godot;

namespace Rupture.Tests;

/// <summary>Does what the fixes of the scene check ask for, as the editor does it but for undo and files.</summary>
sealed class PlainFixes : IFixes
{
    /// <inheritdoc />
    public void Set(Node of, StringName setting, Variant value) => of.Set(setting, value);

    /// <inheritdoc />
    public void Put(Node under, Node made) => under.AddChild(made);

    /// <inheritdoc />
    public void Bake(RuptureBuilding building) => building.BakeParts();

    /// <inheritdoc />
    public void SaveCut(RuptureObject one) => one.SaveCut();
}
