using Godot;

namespace Rupture.Demo;

/// <summary>Flames where a <see cref="RuptureFlame"/> burns, as wide as it reaches. Only a look: put it under the flame.</summary>
public partial class DemoFlame : GpuParticles3D
{
    static readonly GradientTexture1D fade = new() { Gradient = new Gradient { Offsets = new[] { 0f, 0.15f, 0.6f, 1f }, Colors = new[] { new Color(1f, 0.75f, 0.35f, 0f), new Color(1f, 0.6f, 0.2f, 0.55f), new Color(0.9f, 0.25f, 0.05f, 0.3f), new Color(0.3f, 0.05f, 0.02f, 0f) } } };
    static readonly GradientTexture2D round = new() { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f), Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { Colors.White, new Color(1f, 1f, 1f, 0f) } } };

    RuptureFlame flame;

    /// <inheritdoc />
    public override void _Ready()
    {
        flame = GetParent<RuptureFlame>();
        float reach = flame.Get("radius").AsSingle() * 0.45f;
        Amount = 90;
        Lifetime = 0.8;
        Emitting = false;
        CastShadow = ShadowCastingSetting.Off;
        VisibilityAabb = new Aabb(-3f * reach * Vector3.One, 7f * reach * Vector3.One);
        ProcessMaterial = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = reach * 0.5f,
            Direction = Vector3.Up,
            Spread = 12f,
            InitialVelocityMin = reach * 1.2f,
            InitialVelocityMax = reach * 2.6f,
            Gravity = Vector3.Zero,
            ScaleMin = 0.5f,
            ScaleMax = 1.1f,
            ColorRamp = fade,
        };
        DrawPass1 = new QuadMesh
        {
            Size = Vector2.One * reach * 0.8f,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                VertexColorUseAsAlbedo = true,
                AlbedoTexture = round,
                ProximityFadeEnabled = true,
                ProximityFadeDistance = 0.3f,
            },
        };
    }

    /// <inheritdoc />
    public override void _Process(double delta) => Emitting = flame.Enabled;
}
