#if TOOLS
using Godot;
using Rupture.EditorSide;

namespace Rupture;

/// <summary>Rupture in Godot's editor: the Bake button, the preview of the pieces and of the loads, what each setting does and what each tool reaches.</summary>
[Tool]
public partial class RupturePlugin : EditorPlugin
{
    BuildingInspector inspector;
    ToolGizmos gizmos;
    CreateMenu menu;
    ExportCheck export;
    CheckDock check;
    ImpactDock impact;
    SceneEdits edits;
    HeatPreview heat;
    ObjectPreview pieces;
    ObjectGizmos grips;
    MarkGizmos marks;
    PlayLink game;
    UpdateDialog updates;

    /// <inheritdoc />
    public override void _EnterTree()
    {
        heat = new HeatPreview { Name = "HeatPreview" };
        AddChild(heat);
        pieces = new ObjectPreview { Name = "ObjectPreview" };
        AddChild(pieces);
        edits = new SceneEdits(GetUndoRedo());
        impact = ImpactDock.For(edits);
        AddDock(impact);
        game = new PlayLink();
        AddDebuggerPlugin(game);
        inspector = new BuildingInspector { Game = game, Heat = heat, Pieces = pieces, Edits = edits, Impact = impact };
        AddInspectorPlugin(inspector);
        gizmos = new ToolGizmos();
        grips = new ObjectGizmos(edits);
        marks = new MarkGizmos();
        foreach (var one in new EditorNode3DGizmoPlugin[] { gizmos, grips, marks }) AddNode3DGizmoPlugin(one);
        updates = UpdateDialog.For(GetPluginVersion());
        EditorInterface.Singleton.GetBaseControl().AddChild(updates);
        menu = CreateMenu.For(edits, updates);
        AddControlToContainer(CustomControlContainer.SpatialEditorMenu, menu);
        export = new ExportCheck();
        AddExportPlugin(export);
        check = CheckDock.For(edits);
        AddDock(check);
        AutoBake.Offer();
        _ = updates.LookByItself();
    }

    /// <inheritdoc />
    public override bool _Build()
    {
        AutoBake.BakeMissing();
        return true;
    }

    /// <inheritdoc />
    public override bool _Handles(GodotObject @object) => @object is RuptureBuilding;

    /// <inheritdoc />
    public override int _Forward3DGuiInput(Camera3D viewportCamera, InputEvent @event)
    {
        bool taken = @event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, AltPressed: false } click
            && IsInstanceValid(inspector.Loads) && inspector.Loads.Pick(viewportCamera.ProjectRayOrigin(click.Position), viewportCamera.ProjectRayNormal(click.Position));
        return (int)(taken ? AfterGuiInput.Stop : AfterGuiInput.Pass);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        RemoveInspectorPlugin(inspector);
        foreach (var one in new EditorNode3DGizmoPlugin[] { gizmos, grips, marks }) RemoveNode3DGizmoPlugin(one);
        RemoveControlFromContainer(CustomControlContainer.SpatialEditorMenu, menu);
        menu.QueueFree();
        updates.QueueFree();
        RemoveDebuggerPlugin(game);
        RemoveExportPlugin(export);
        RemoveDock(check);
        check.QueueFree();
        RemoveDock(impact);
        impact.QueueFree();
        heat.QueueFree();
        pieces.QueueFree();
    }
}
#endif
