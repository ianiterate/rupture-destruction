using Godot;

namespace Rupture.Showcase;

/// <summary>The bright streak of a bullet: drawn from where it was to where it is.</summary>
public partial class Tracer : MeshInstance3D
{
    const float Longest = 5f;       // m

    static readonly CylinderMesh streak = new() { TopRadius = 0.012f, BottomRadius = 0.012f, Height = 1f, RadialSegments = 6, Rings = 0 };
    static readonly StandardMaterial3D look = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(6f, 3.6f, 1.6f),
        DisableReceiveShadows = true,
    };

    Vector3 begun;

    /// <summary>Initializes a new instance of the <see cref="Tracer"/> class, unseen until its bullet flies.</summary>
    public Tracer() => (Mesh, MaterialOverride, CastShadow, TopLevel, Visible, PhysicsInterpolationMode) = (streak, look, ShadowCastingSetting.Off, true, false, PhysicsInterpolationModeEnum.Off);

    /// <inheritdoc />
    public override void _Ready() => begun = GetParent<Node3D>().GlobalPosition;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var body = GetParent<RigidBody3D>();
        var way = body.LinearVelocity;
        var at = body.GetGlobalTransformInterpolated().Origin;
        float speed = way.Length(), length = Mathf.Min(Longest, at.DistanceTo(begun));
        Visible = speed > 40f && length > 0.3f;
        if (!Visible) return;
        way /= speed;
        GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)).Scaled(Vector3.One).ScaledLocal(new Vector3(1f, length, 1f)), at - way * (length / 2f));
    }
}
