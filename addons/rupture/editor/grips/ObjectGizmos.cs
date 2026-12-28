#if TOOLS
using System;
using Godot;

namespace Rupture.EditorSide;

/// <summary>
/// What is set on a selected <see cref="RuptureObject"/> by dragging in the 3D view: the point where the cracks gather, the box that
/// breaks, and where the cells of a honeycomb lie.
/// </summary>
[Tool]
public partial class ObjectGizmos : EditorNode3DGizmoPlugin
{
    const int MostPoints = 10;      // of one grip: the number of a handle says which grip it is of, and which of its points

    static readonly ObjectGrip[] grips = { new FocusGrip(), new RegionGrip(), new CellGrip() };

    readonly SceneEdits edits;

    /// <summary>Initializes a new instance of the <see cref="ObjectGizmos"/> class. (Godot makes one without anything while it reloads our code.)</summary>
    public ObjectGizmos() { }

    /// <summary>Initializes a new instance of the <see cref="ObjectGizmos"/> class.</summary>
    /// <param name="edits">What it changes the scene through.</param>
    internal ObjectGizmos(SceneEdits edits)
    {
        this.edits = edits;
        foreach (var grip in grips) CreateMaterial(grip.GetType().Name, grip.Colour, onTop: true);
        CreateHandleMaterial("handles");
    }

    /// <inheritdoc />
    public override string _GetGizmoName() => "Rupture objects";

    /// <inheritdoc />
    public override bool _HasGizmo(Node3D forNode3D) => forNode3D is RuptureObject;

    static bool IsSelected(Node one) => EditorInterface.Singleton.GetSelection().GetSelectedNodes().Contains(one);

    /// <inheritdoc />
    public override void _Redraw(EditorNode3DGizmo gizmo)
    {
        gizmo.Clear();
        if (gizmo.GetNode3D() is not RuptureObject one || !IsSelected(one)) return;
        for (int g = 0; g < grips.Length; g++)
        {
            if (!grips[g].IsFor(one)) continue;
            var lines = new ToolOutline();
            grips[g].Draw(one, lines);
            gizmo.AddLines(lines.strong.ToArray(), GetMaterial(grips[g].GetType().Name, gizmo));
            var points = grips[g].Points(one);
            int first = g * MostPoints;
            gizmo.AddHandles(points, GetMaterial("handles", gizmo), Array.ConvertAll(points, _ => first++));
        }
    }

    static (ObjectGrip grip, int point) Held(int handle) => (grips[handle / MostPoints], handle % MostPoints);

    static StringName SettingOf(int handle)
    {
        var (grip, point) = Held(handle);
        return grip.Setting(point);
    }

    /// <inheritdoc />
    public override string _GetHandleName(EditorNode3DGizmo gizmo, int handleId, bool secondary) => SettingOf(handleId).ToString().Capitalize();

    /// <inheritdoc />
    public override Variant _GetHandleValue(EditorNode3DGizmo gizmo, int handleId, bool secondary) => gizmo.GetNode3D().Get(SettingOf(handleId));

    /// <inheritdoc />
    public override void _SetHandle(EditorNode3DGizmo gizmo, int handleId, bool secondary, Camera3D camera, Vector2 screenPos)
    {
        if (gizmo.GetNode3D() is not RuptureObject one) return;
        var (grip, point) = Held(handleId);
        one.Set(grip.Setting(point), grip.Drag(one, point, Sight.Of(camera, screenPos, one.GlobalTransform)));
    }

    /// <inheritdoc />
    public override void _CommitHandle(EditorNode3DGizmo gizmo, int handleId, bool secondary, Variant restore, bool cancel)
    {
        var one = gizmo.GetNode3D();
        var setting = SettingOf(handleId);
        var now = one.Get(setting);
        one.Set(setting, restore);
        if (!cancel) edits.Set(one, setting, now);
    }
}
#endif
