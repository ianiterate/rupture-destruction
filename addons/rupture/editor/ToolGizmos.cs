#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>Draws what a tool reaches in the 3D view: a charge's blast, a flame's heat, the box of a wind, the column of a twister.</summary>
[Tool]
public partial class ToolGizmos : EditorNode3DGizmoPlugin
{
    /// <summary>Initializes a new instance of the <see cref="ToolGizmos"/> class.</summary>
    public ToolGizmos()
    {
        CreateMaterial("warm", new Color(1f, 0.5f, 0.1f));
        CreateMaterial("warm_faint", new Color(1f, 0.5f, 0.1f, 0.35f));
        CreateMaterial("wind", new Color(0.4f, 0.75f, 1f));
        CreateMaterial("wind_faint", new Color(0.4f, 0.75f, 1f, 0.35f));
    }

    /// <inheritdoc />
    public override string _GetGizmoName() => "Rupture tools";

    /// <inheritdoc />
    public override bool _HasGizmo(Node3D forNode3D) => forNode3D is RuptureTool;

    /// <inheritdoc />
    public override void _Redraw(EditorNode3DGizmo gizmo)
    {
        gizmo.Clear();
        if (gizmo.GetNode3D() is not RuptureTool tool) return;
        var lines = tool.Outline();
        string look = lines.warm ? "warm" : "wind";
        if (lines.strong.Count > 0)
        {
            gizmo.AddLines(lines.strong.ToArray(), GetMaterial(look, gizmo));
            gizmo.AddCollisionSegments(lines.strong.ToArray());     // (a click on it selects the tool)
        }
        if (lines.faint.Count > 0) gizmo.AddLines(lines.faint.ToArray(), GetMaterial(look + "_faint", gizmo));
    }
}
#endif
