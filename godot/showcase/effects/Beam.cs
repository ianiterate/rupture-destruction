using Godot;

namespace Rupture.Showcase;

/// <summary>A laser: a bright line with a glow round it, sparks where it ends, and the light of that.</summary>
public partial class Beam : Node3D
{
    static readonly CylinderMesh rod = new() { TopRadius = 1f, BottomRadius = 0.3f, Height = 1f, RadialSegments = 10, Rings = 0, CapTop = false, CapBottom = false };

    readonly OmniLight3D light = new() { LightColor = new Color(1f, 0.32f, 0.12f), OmniRange = 7f, LightEnergy = 5f };
    MeshInstance3D core, glow;
    GpuParticles3D sparks;
    float time;

    /// <inheritdoc />
    public override void _Ready()
    {
        core = Line(new Color(14f, 6f, 3.4f), false);
        glow = Line(new Color(2.4f, 0.3f, 0.06f, 0.35f), true);
        sparks = new GpuParticles3D
        {
            Amount = 90,
            Lifetime = 0.7,
            Emitting = false,
            LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(Vector3.One * -6f, Vector3.One * 12f),
            DrawPass1 = Puffs.Quad(0.05f, true),
            ProcessMaterial = new ParticleProcessMaterial
            {
                Direction = Vector3.Up,
                Spread = 75f,
                InitialVelocityMin = 1.5f,
                InitialVelocityMax = 7f,
                Gravity = new Vector3(0f, -9.8f, 0f),
                ScaleMin = 0.5f,
                ScaleMax = 1.5f,
                ColorRamp = Puffs.Over(new Color(10f, 6f, 3f, 1f), new Color(6f, 1.6f, 0.3f, 1f), new Color(1f, 0.1f, 0f, 0f)),
            },
        };
        AddChild(sparks);
        AddChild(light);
        Off();
    }

    MeshInstance3D Line(Color colour, bool soft)
    {
        var made = new MeshInstance3D
        {
            Mesh = rod,
            TopLevel = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = colour,
                Transparency = soft ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                BlendMode = soft ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
                CullMode = soft ? BaseMaterial3D.CullModeEnum.Back : BaseMaterial3D.CullModeEnum.Disabled,
            },
        };
        AddChild(made);
        return made;
    }

    /// <summary>It shines.</summary>
    /// <param name="from">From here.</param>
    /// <param name="to">To here.</param>
    /// <param name="side">The way the surface there faces.</param>
    /// <param name="wide">How wide it is, m.</param>
    /// <param name="met">Whether it meets anything there.</param>
    internal void On(Vector3 from, Vector3 to, Vector3 side, float wide, bool met)
    {
        float length = from.DistanceTo(to);
        if (length < 0.01f) return;
        var turn = new Basis(new Quaternion(Vector3.Up, (to - from) / length));
        foreach (var (line, thick) in new[] { (core, wide * 0.5f), (glow, wide * 2.2f) })
        {
            line.Visible = true;
            line.GlobalTransform = new Transform3D(turn.ScaledLocal(new Vector3(thick, length, thick)), (from + to) / 2f);
        }

        sparks.Emitting = light.Visible = met;
        sparks.GlobalTransform = new Transform3D(Mathf.Abs(side.Y) > 0.99f ? Basis.Identity : new Basis(new Quaternion(Vector3.Up, side)), to);
        light.GlobalPosition = to + side * 0.25f;
    }

    /// <summary>It does not.</summary>
    internal void Off() => core.Visible = glow.Visible = sparks.Emitting = light.Visible = false;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += (float)delta;
        light.LightEnergy = 5f + 1.4f * Mathf.Sin(time * 61f) + Mathf.Sin(time * 93f);
    }
}
