using Godot;

namespace Rupture.Showcase;

/// <summary>A flame: fire that rises, smoke over it, and its light, which flickers. Only its look.</summary>
public partial class Fire : Node3D
{
    readonly OmniLight3D light = new() { LightColor = new Color(1f, 0.56f, 0.22f), ShadowEnabled = false, OmniAttenuation = 1.2f, LightVolumetricFogEnergy = 2f };
    GpuParticles3D flames, smoke;
    float time, share;

    /// <summary>How wide it is, m.</summary>
    internal float Wide { get; init; } = 1f;

    /// <summary>Whether it burns.</summary>
    internal bool Burns { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        flames = Rising(110, 0.85f, Puffs.Quad(Wide * 0.95f, true), Wide * 1.5f, Wide * 3.2f, Puffs.Grows(0.9f, 0.25f), Puffs.Over(new Color(2.2f, 0.9f, 0.25f, 0f), new Color(2.6f, 0.95f, 0.2f, 0.5f), new Color(1.4f, 0.3f, 0.04f, 0.32f), new Color(0.3f, 0.04f, 0f, 0f)));
        smoke = Rising(36, 2.6f, Puffs.Quad(Wide * 1.4f, false), Wide * 1.6f, Wide * 2.6f, Puffs.Grows(0.5f, 1.8f), Puffs.Over(new Color(0.1f, 0.09f, 0.08f, 0f), new Color(0.1f, 0.095f, 0.09f, 0.16f), new Color(0.2f, 0.2f, 0.2f, 0.09f), new Color(0.3f, 0.3f, 0.3f, 0f)));
        light.OmniRange = 6f + Wide * 5f;
        light.Position = Vector3.Up * Wide * 0.8f;
        light.Visible = false;
        AddChild(light);
    }

    GpuParticles3D Rising(int count, float life, Mesh look, float slow, float fast, CurveTexture grows, GradientTexture1D colours)
    {
        var made = new GpuParticles3D
        {
            Amount = count,
            Lifetime = life,
            Emitting = false,
            DrawPass1 = look,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-6f, -4f, -6f) * Wide, new Vector3(12f, 18f, 12f) * Wide),
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
                EmissionSphereRadius = Wide * 0.42f,
                Direction = Vector3.Up,
                Spread = 11f,
                InitialVelocityMin = slow,
                InitialVelocityMax = fast,
                Gravity = Vector3.Zero,
                ScaleMin = 0.5f,
                ScaleMax = 1.15f,
                ScaleCurve = grows,
                AngleMin = 0f,
                AngleMax = 360f,
                ColorRamp = colours,
                TurbulenceEnabled = true,
                TurbulenceNoiseStrength = 0.6f,
                TurbulenceNoiseScale = 2.5f,
                TurbulenceInfluenceMin = 0.03f,
                TurbulenceInfluenceMax = 0.12f,
            },
        };
        AddChild(made);
        return made;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += (float)delta;
        flames.Emitting = smoke.Emitting = Burns;
        share = Mathf.MoveToward(share, Burns ? 1f : 0f, (float)delta * 4f);
        light.Visible = share > 0f;
        light.LightEnergy = share * (3.4f + 0.7f * Mathf.Sin(time * 23f) + 0.5f * Mathf.Sin(time * 37.3f) + 0.4f * Mathf.Sin(time * 11.7f));
    }
}
