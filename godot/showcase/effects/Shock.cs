using Godot;

namespace Rupture.Showcase;

/// <summary>What a shockwave looks like: a shell of dense air that runs outward, and the dust it takes off the floor.</summary>
public partial class Shock : Node3D
{
    const string Shell = "res://showcase/effects/shock.gdshader";
    const int Puffed = 90;

    readonly ShaderMaterial look = new() { Shader = GD.Load<Shader>(Shell) };
    MeshInstance3D shell;
    GpuParticles3D dust;
    ParticleProcessMaterial blown;
    float radius, speed, waits, way = -1f;

    /// <inheritdoc />
    public override void _Ready()
    {
        shell = new MeshInstance3D
        {
            Mesh = new Godot.SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 96, Rings = 48 },
            MaterialOverride = look,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(shell);
        blown = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring,
            EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = 1f,
            EmissionRingInnerRadius = 0.6f,
            EmissionRingHeight = 0.1f,
            Direction = Vector3.Up,
            Spread = 25f,
            InitialVelocityMin = 0.2f,
            InitialVelocityMax = 1.1f,
            RadialVelocityMin = 6f,
            RadialVelocityMax = 12f,
            RadialVelocityCurve = Puffs.Grows(1f, 0f),
            Gravity = new Vector3(0f, 0.1f, 0f),
            ScaleMin = 0.5f,
            ScaleMax = 1.3f,
            ScaleCurve = Puffs.Grows(0.4f, 1.6f),
            ColorRamp = Puffs.Over(new Color(0.6f, 0.57f, 0.52f, 0f), new Color(0.6f, 0.57f, 0.52f, 0.22f), new Color(0.6f, 0.57f, 0.52f, 0.1f), new Color(0.6f, 0.57f, 0.52f, 0f)),
        };
        dust = new GpuParticles3D
        {
            Amount = Puffed,
            Lifetime = 2.2f,
            OneShot = true,
            Explosiveness = 0.9f,
            Emitting = false,
            ProcessMaterial = blown,
            DrawPass1 = Puffs.Quad(1.5f, false),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-20f, -1f, -20f), new Vector3(40f, 8f, 40f)),
        };
        AddChild(dust);
    }

    /// <summary>It runs off.</summary>
    /// <param name="at">From where, in the world.</param>
    /// <param name="reach">How far, m.</param>
    /// <param name="fast">m/s; 0: it is everywhere at once.</param>
    /// <param name="after">How long it waits first, s.</param>
    internal void At(Vector3 at, float reach, float fast, float after)
    {
        GlobalPosition = at;
        (radius, speed, waits, way) = (reach, fast > 0f ? fast : 400f, after, 0f);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (way < 0f || (waits -= (float)delta) > 0f) return;
        if (way == 0f) dust.Restart();
        way += speed * (float)delta;
        shell.Visible = way < radius;
        if (!shell.Visible) { way = -1f; return; }
        shell.Scale = Vector3.One * way;
        look.SetShaderParameter("share", 1f - way / radius);
    }
}
