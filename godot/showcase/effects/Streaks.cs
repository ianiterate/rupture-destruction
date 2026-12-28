using Godot;

namespace Rupture.Showcase;

/// <summary>Moving air: thin streaks that go forward from here. Only its look.</summary>
public partial class Streaks : GpuParticles3D
{
    /// <summary>Half as wide and half as high as the air that moves, m.</summary>
    internal Vector2 Half { get; init; } = new(5.5f, 3.2f);

    /// <summary>Whether it blows.</summary>
    internal bool Blows { get => Emitting; set => Emitting = value; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Amount = 160;
        Lifetime = 0.9;
        Emitting = false;
        LocalCoords = false;
        CastShadow = ShadowCastingSetting.Off;
        VisibilityAabb = new Aabb(Vector3.One * -26f, Vector3.One * 52f);
        TransformAlign = TransformAlignEnum.YToVelocity;
        var look = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        DrawPass1 = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.008f, Height = 1.3f, RadialSegments = 4, Rings = 0, Material = look };
        ProcessMaterial = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(Half.X, Half.Y, 1f),
            Direction = Vector3.Forward,
            Spread = 2.5f,
            InitialVelocityMin = 16f,
            InitialVelocityMax = 26f,
            Gravity = Vector3.Zero,
            ColorRamp = Puffs.Over(new Color(1f, 0.97f, 0.92f, 0f), new Color(1f, 0.97f, 0.92f, 0.32f), new Color(1f, 0.97f, 0.92f, 0f)),
        };
    }
}
