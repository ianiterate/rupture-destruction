#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

// The handles of an object, dragged with the mouse as a person does; its points and slices; the links; and its pieces saved as a scene.
public partial class CheckPlugin
{
    async Task Handles()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        var column = root.GetNode<RuptureObject>("ColumnLeft");
        await Look(column, 5f);
        GD.Print("CHECK says: ", Panel().About);
        column.Set("focus_strength", 0.7f);
        column.Set("focus", new Vector3(0f, 1.5f, 0f));
        column.Set("use_break_region", true);
        column.Set("break_region", new Aabb(-0.5f, 0.6f, -0.5f, 1f, 1.8f, 1f));
        await Wait(0.6); Shoot("handles_1");
        await Drag(column, column.ToGlobal(new Vector3(0f, 1.5f, 0f)), new Vector2(0f, -60f));
        GD.Print("CHECK focus after dragging 60 px up: ", column.Get("focus"));
        await Drag(column, column.ToGlobal(new Vector3(0f, 2.4f, 0f)), new Vector2(0f, 50f));
        GD.Print("CHECK region after dragging its top 50 px down: ", column.Get("break_region"));
        GetUndoRedo().GetHistoryUndoRedo(GetUndoRedo().GetObjectHistoryId(root)).Undo();
        GD.Print("CHECK region after undo: ", column.Get("break_region"));
        Panel().Preview(0.15f);
        await Wait(0.6); Shoot("handles_2_pieces");
        GD.Print("CHECK pieces: ", Panel().Says);
        Panel().Preview(0f);
        column.Set("use_break_region", false);
        await Cells(root.GetNode<RuptureObject>("Pane"));
        await Marks(root.GetNode<RuptureObject>("ColumnRight"));
    }

    static ObjectPanel Panel() => Find<ObjectPanel>(EditorInterface.Singleton.GetInspector());

    async Task Look(RuptureObject one, float away)
    {
        SceneEdits.Choose(one);
        EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D().LookAtFromPosition(one.GlobalPosition + new Vector3(0.35f, 0.4f, 0.9f).Normalized() * away + Vector3.Up, one.GlobalPosition + Vector3.Up * 1.4f);
        await Wait(1);
    }

    async Task Cells(RuptureObject pane)
    {
        pane.Set("own_style", true);
        pane.Set("pattern", (int)FracturePattern.Hexagon);
        pane.Set("axis_mode", 1);
        pane.Set("cell_size", 0.2f);
        await Look(pane, 4f);
        GD.Print("CHECK says: ", Panel().About);
        Panel().Preview(0.1f);
        await Wait(0.6); Shoot("handles_3_cells");
        Panel().Preview(0f);
    }

    async Task Marks(RuptureObject column)
    {
        column.Set("pattern", (int)FracturePattern.Slices);
        await Look(column, 5f);
        for (int i = 0; i < 3; i++) { Find<ObjectButtons>(EditorInterface.Singleton.GetInspector()).Mark("Slice", 0.6f, new Vector3(35f, 180f, 35f)); await Wait(0.5); }
        GD.Print("CHECK selected: ", EditorInterface.Singleton.GetSelection().GetSelectedNodes()[0].Name, ", ", Panel().About);
        Panel().Preview(0.35f);
        await Wait(0.6); Shoot("handles_4_slices");
        GD.Print("CHECK sliced: ", Panel().Says);
        ((Node3D)EditorInterface.Singleton.GetSelection().GetSelectedNodes()[0]).Position += Vector3.Up * 0.5f;
        await Wait(0.6);
        GD.Print("CHECK still shown after the marker was moved: ", Panel().Says);
        column.Set("pattern", (int)FracturePattern.Voronoi);
        SceneEdits.Choose(column);
        await Wait(0.6);
        var pieces = Find<ObjectPreview>(GetTree().Root);
        pieces.Links = true;
        Panel().Preview(0.02f);
        await Wait(0.6); Shoot("handles_5_links");
        var buttons = Find<ObjectButtons>(EditorInterface.Singleton.GetInspector());
        buttons.TryAnother();
        GD.Print("CHECK seed: ", column.Get("seed"));
        buttons.SavePieces();
        var made = GD.Load<PackedScene>(EditorInterface.Singleton.GetEditedSceneRoot().SceneFilePath.GetBaseName() + "_ColumnRight_pieces.scn").Instantiate();
        GD.Print("CHECK saved as a scene: ", made.GetChildCount(), " pieces, the first with ", ((MeshInstance3D)made.GetChild(0)).Mesh.GetSurfaceCount(), " surfaces");
        made.Free();
    }

    // Presses, moves and lets go in the 3D view, from a point of the scene.
    async Task Drag(Node3D of, Vector3 from, Vector2 by)
    {
        var view = EditorInterface.Singleton.GetEditorViewport3D();
        var at = ((Control)view.GetParent()).GetGlobalTransformWithCanvas() * view.GetCamera3D().UnprojectPosition(from);
        var window = of.GetTree().Root;
        window.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Wait(0.1);
        window.PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Wait(0.1);
        for (int i = 1; i <= 5; i++) { window.PushInput(new InputEventMouseMotion { Position = at + by * i / 5f, GlobalPosition = at + by * i / 5f, Relative = by / 5f, ButtonMask = MouseButtonMask.Left }); await Wait(0.05); }
        window.PushInput(new InputEventMouseButton { Position = at + by, GlobalPosition = at + by, ButtonIndex = MouseButton.Left, Pressed = false });
        await Wait(0.2);
    }
}
#endif
