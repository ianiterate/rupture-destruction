#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>What a Marker3D under a <see cref="RuptureObject"/> means to that: a red dot for a point of the Custom pattern, and the plane it cuts along for Slices.</summary>
[Tool]
public partial class MarkGizmos : EditorNode3DGizmoPlugin
{
    /// <summary>Initializes a new instance of the <see cref="MarkGizmos"/> class.</summary>
    public MarkGizmos()
    {
        CreateMaterial("dot", new Color(0.9f, 0.15f, 0.1f), onTop: true);
        CreateMaterial("plane", new Color(1f, 0.55f, 0.12f, 0.16f));
        CreateMaterial("edge", new Color(1f, 0.55f, 0.12f));
    }

    /// <inheritdoc />
    public override string _GetGizmoName() => "Rupture points and slices";

    /// <inheritdoc />
    public override bool _HasGizmo(Node3D forNode3D) => forNode3D is Marker3D && forNode3D.GetParent() is RuptureObject;

    /// <inheritdoc />
    public override void _Redraw(EditorNode3DGizmo gizmo)
    {
        gizmo.Clear();
        if (gizmo.GetNode3D().GetParent() is not RuptureObject one || ObjectBody.Of(one) is not { } body) return;
        float across = (body.Frame.AffineInverse() * body.Meshes[0].Mesh.GetAabb()).Size.Length();
        if (one.PatternInUse.pattern == FracturePattern.Custom)
        {
            float dot = across * 0.012f;
            gizmo.AddMesh(new SphereMesh { Radius = dot, Height = dot * 2f, RadialSegments = 12, Rings = 6 }, GetMaterial("dot", gizmo));
        }

        if (one.PatternInUse.pattern != FracturePattern.Slices) return;
        // (Square to the marker's up, and a little larger than what it cuts.)
        float half = across * 0.55f;
        Vector3 x = Vector3.Right * half, z = Vector3.Back * half;
        gizmo.AddMesh(new PlaneMesh { Size = Vector2.One * (2f * half) }, GetMaterial("plane", gizmo));
        gizmo.AddLines(new[] { -x - z, x - z, x - z, x + z, x + z, z - x, z - x, -x - z }, GetMaterial("edge", gizmo));
    }
}
#endif
