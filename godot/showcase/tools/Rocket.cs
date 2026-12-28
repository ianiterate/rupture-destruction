using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>A rocket in flight, with its flame and the smoke behind it.</summary>
public partial class Rocket : Node3D
{
    const float Life = 4f, Before = 0.25f;      // s, m

    readonly Hum roar = new("rocket_fly", 0.5f) { Strength = 1f };
    GpuParticles3D trail;
    float age;
    bool gone;

    /// <summary>The way it flies.</summary>
    internal Vector3 Way { get; init; }

    /// <summary>How fast, m/s.</summary>
    internal float Speed { get; init; }

    /// <summary>What happens where it meets something.</summary>
    internal Action<Vector3> Met { get; init; }

    /// <inheritdoc />
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        Part(new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 0.8f }, 0f, ToolLooks.Paint);
        Part(new CylinderMesh { TopRadius = 0f, BottomRadius = 0.07f, Height = 0.24f }, 0.52f, ToolLooks.Iron);
        Part(new CylinderMesh { TopRadius = 0.075f, BottomRadius = 0.05f, Height = 0.1f }, -0.44f, ToolLooks.Iron);
        for (int i = 0; i < 4; i++)
        {
            var fin = Part(new Godot.BoxMesh { Size = new Vector3(0.3f, 0.2f, 0.012f) }, -0.3f, ToolLooks.Iron);
            fin.Basis = new Basis(Vector3.Back, i * Mathf.Pi / 4f) * fin.Basis;
        }

        AddChild(new OmniLight3D { Position = Vector3.Back * 0.7f, LightColor = new Color(1f, 0.6f, 0.25f), LightEnergy = 3f, OmniRange = 7f });
        trail = new GpuParticles3D
        {
            Amount = 150,
            Lifetime = 1.1,
            LocalCoords = false,
            Position = Vector3.Back * 0.55f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(Vector3.One * -70f, Vector3.One * 140f),
            DrawPass1 = Puffs.Quad(0.5f, false),
            ProcessMaterial = new ParticleProcessMaterial
            {
                Direction = Vector3.Back,
                Spread = 14f,
                InitialVelocityMin = 2f,
                InitialVelocityMax = 5f,
                DampingMin = 2f,
                DampingMax = 4f,
                Gravity = new Vector3(0f, 0.4f, 0f),
                ScaleMin = 0.5f,
                ScaleMax = 1.1f,
                ScaleCurve = Puffs.Grows(0.25f, 1.9f),
                ColorRamp = Puffs.Over(new Color(5f, 2.4f, 0.7f, 0.9f), new Color(0.5f, 0.46f, 0.43f, 0.42f), new Color(0.55f, 0.54f, 0.52f, 0.2f), new Color(0.6f, 0.6f, 0.6f, 0f)),
            },
        };
        AddChild(trail);
        AddChild(roar);
    }

    // (Its parts lie along its way, -Z.)
    MeshInstance3D Part(Mesh mesh, float ahead, Material look)
    {
        var made = new MeshInstance3D { Mesh = mesh, MaterialOverride = look, Transform = new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2f), new Vector3(0f, 0f, -ahead)) };
        AddChild(made);
        return made;
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        age += (float)delta;
        if (gone) { if (age > 1.5f) QueueFree(); return; }
        Vector3 from = GlobalPosition, to = from + Way * (Speed * (float)delta);
        using var ask = PhysicsRayQueryParameters3D.Create(from, to + Way * 0.6f);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ask);
        if (hit.Count == 0 && age < Life) { GlobalPosition = to; return; }
        Met(hit.Count > 0 ? hit["position"].AsVector3() - Way * Before : to);
        gone = true;
        age = 0f;
        roar.Strength = 0f;
        trail.Emitting = false;
        foreach (var one in GetChildren()) if (one is Node3D look && look != trail) look.Visible = false;
    }
}
