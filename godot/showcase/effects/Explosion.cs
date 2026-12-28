using Godot;

namespace Rupture.Showcase;

/// <summary>What an explosion looks like: a flash, a ball of fire that turns to smoke, and sparks. Rupture itself does what it does to things.</summary>
public partial class Explosion : Node3D
{
    readonly Flash flash = new();
    GpuParticles3D fire, smoke, sparks;

    /// <inheritdoc />
    public override void _Ready()
    {
        fire = Burst(46, 0.75f, Puffs.Quad(2.4f, true), new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.7f,
            Direction = Vector3.Up,
            Spread = 180f,
            InitialVelocityMin = 2f,
            InitialVelocityMax = 9f,
            DampingMin = 9f,
            DampingMax = 14f,
            Gravity = new Vector3(0f, 1.5f, 0f),
            ScaleMin = 0.5f,
            ScaleMax = 1.25f,
            ScaleCurve = Puffs.Grows(0.45f, 1.5f),
            AngleMin = 0f,
            AngleMax = 360f,
            ColorRamp = Puffs.Over(new Color(7f, 4.6f, 2f, 1f), new Color(4f, 1.5f, 0.35f, 0.7f), new Color(0.9f, 0.18f, 0.03f, 0.3f), new Color(0.1f, 0.02f, 0f, 0f)),
        });
        smoke = Burst(34, 3.4f, Puffs.Quad(3.2f, false), new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 1f,
            Direction = Vector3.Up,
            Spread = 85f,
            InitialVelocityMin = 1.5f,
            InitialVelocityMax = 6.5f,
            DampingMin = 2.2f,
            DampingMax = 4f,
            Gravity = new Vector3(0f, 0.7f, 0f),
            ScaleMin = 0.5f,
            ScaleMax = 1.3f,
            ScaleCurve = Puffs.Grows(0.35f, 1.7f),
            ColorRamp = Puffs.Over(new Color(0.22f, 0.17f, 0.14f, 0f), new Color(0.2f, 0.18f, 0.17f, 0.5f), new Color(0.3f, 0.29f, 0.28f, 0.28f), new Color(0.4f, 0.39f, 0.38f, 0.1f), new Color(0.4f, 0.4f, 0.4f, 0f)),
        });
        sparks = Burst(70, 1.1f, Puffs.Quad(0.09f, true), new ParticleProcessMaterial
        {
            Direction = Vector3.Up,
            Spread = 110f,
            InitialVelocityMin = 6f,
            InitialVelocityMax = 24f,
            Gravity = new Vector3(0f, -9.8f, 0f),
            ScaleMin = 0.5f,
            ScaleMax = 1.4f,
            ColorRamp = Puffs.Over(new Color(9f, 5.5f, 2f, 1f), new Color(6f, 2f, 0.4f, 1f), new Color(2f, 0.3f, 0f, 0f)),
        });
        AddChild(flash);
    }

    GpuParticles3D Burst(int count, float life, Mesh look, ParticleProcessMaterial how)
    {
        var made = new GpuParticles3D
        {
            Amount = count,
            Lifetime = life,
            OneShot = true,
            Explosiveness = 0.95f,
            Emitting = false,
            ProcessMaterial = how,
            DrawPass1 = look,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(Vector3.One * -20f, Vector3.One * 40f),
        };
        AddChild(made);
        return made;
    }

    /// <summary>It goes off.</summary>
    /// <param name="at">Where, in the world.</param>
    /// <param name="radius">How far it reaches, m.</param>
    internal void At(Vector3 at, float radius)
    {
        GlobalPosition = at;
        float size = Mathf.Clamp(radius / 5f, 0.35f, 2.4f);
        Scale = Vector3.One * size;
        Visible = true;
        foreach (var one in new[] { fire, smoke, sparks }) one.Restart();
        flash.At(at, 26f * size, 14f + 9f * size, 0.45f);
    }

    /// <summary>Its smoke is gone at once.</summary>
    internal void Clear() => Visible = false;
}
