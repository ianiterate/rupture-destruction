#if TOOLS
using System;
using Godot;

namespace Rupture.EditorSide;

/// <summary>What can be done to an object at a press: another pattern, one more point or slice, and its pieces saved.</summary>
[Tool]
public partial class ObjectButtons : HFlowContainer
{
    /// <summary>The object they are for.</summary>
    public RuptureObject Broken { get; set; }

    /// <summary>What changes the scene, so that it can be undone.</summary>
    internal SceneEdits Edits { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        var pattern = Broken.PatternInUse.pattern;
        if (pattern == FracturePattern.Custom) Add("Add Point", "One more piece: a Marker3D under it, near its middle, selected so that you can move it at once. Delete the marker to take it away.", () => Mark("Point", 0.5f, Vector3.Zero));
        if (pattern == FracturePattern.Slices) Add("Add Slice", "One more plane that cuts right through: a Marker3D under it, selected so that you can move and turn it at once. Delete the marker to take it away.", () => Mark("Slice", 0.4f, new Vector3(35f, 180f, 35f)));
        Add("Try Another Pattern", "Another seed: the same settings, cut another way.", TryAnother);
        Add("Save Cut", "Cuts it now and keeps the pieces in a file beside its scene, so that nothing is cut when the scene starts. Save again after another mesh, size or setting of the cut.", () => Edits.SaveCut(Broken));
        Add("Save Pieces as Scene", "Saves the pieces in a scene of their own beside this one, each with its mesh and something solid, to place by hand or to give another object as a broken version.", SavePieces);
    }

    void Add(string text, string tip, Action press)
    {
        var button = new Button { Text = text, TooltipText = tip };
        button.Pressed += press;
        AddChild(button);
    }

    /// <summary>Cuts it another way.</summary>
    public void TryAnother() => Edits.Set(Broken, Settings.NameOf(nameof(BreakableObject.seed)), Broken.Asks<BreakableObject>().seed + 1);

    /// <summary>Puts a marker under the object, about its middle, and selects it.</summary>
    /// <param name="name">What it is called.</param>
    /// <param name="reach">How far from the middle at most, as a share of half the object's size.</param>
    /// <param name="turn">How far it is turned at most, degrees.</param>
    public void Mark(string name, float reach, Vector3 turn)
    {
        if (ObjectBody.Of(Broken) is not { } body) { SceneEdits.Complain($"{Broken.Name} has no mesh yet: put a MeshInstance3D under it first."); return; }
        var box = body.Frame.AffineInverse() * body.Meshes[0].Mesh.GetAabb();
        var mark = new Marker3D { Name = name, GizmoExtents = box.Size.Length() * 0.05f, Position = box.GetCenter() + Any() * box.Size * 0.5f * reach, RotationDegrees = Any() * turn };
        Edits.Put(Broken, mark);
        SceneEdits.Choose(mark);

        static Vector3 Any() => new((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0));
    }

    /// <summary>Saves the pieces as a scene.</summary>
    public void SavePieces()
    {
        if (PiecesScene.Of(Broken) is not { } scene) { SceneEdits.Complain($"{Broken.Name} could not be cut. Is there a mesh under it that is closed and has thickness?"); return; }
        string path = SavedBeside.PlaceFor(Broken, "pieces", ".scn");
        if (ResourceSaver.Save(scene, path, ResourceSaver.SaverFlags.Compress) != Error.Ok) { SceneEdits.Complain($"The pieces could not be saved at {path}."); return; }
        EditorInterface.Singleton.GetResourceFilesystem().Scan();
        EditorInterface.Singleton.GetEditorToaster().PushToast($"Saved the pieces of {Broken.Name} at {path}. They are at real size: place the scene where it stands, at scale 1.", EditorToaster.Severity.Info);
    }
}
#endif
