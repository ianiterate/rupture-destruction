using Godot;

namespace Rupture.Showcase;

/// <summary>Bakes the buildings of the showcase and ends: tools/godot-bake.sh showcase.</summary>
public partial class BakeShowcase : Node
{
    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (var (name, make) in Frames.All)
        {
            // (Never in the tree: nothing of it is in play.)
            var building = make();
            var saved = ResourceSaver.Save(building.BakeParts(), Frames.PathOf(name), ResourceSaver.SaverFlags.Compress);
            GD.Print($"{Frames.PathOf(name)}: {building.Structure.Summary} {(saved == Error.Ok ? "" : saved.ToString())}");
            building.Free();
        }

        GetTree().Quit();
    }
}
