using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The bright streak of a bullet. It flies straight from the muzzle to the first thing on its way and ends there.
/// Where a bullet goes after it was turned aside is not shown: a streak that lies across the target would look like a shot from the side.
/// </summary>
public partial class Tracer : MeshInstance3D
{
    const float Longest = 5f, Far = 150f, Beyond = 0.1f, Straight = 0.998f, Slowest = 40f;       // m, m, m, the cosine of the most it may turn, m/s

    static readonly CylinderMesh streak = new() { TopRadius = 0.012f, BottomRadius = 0.002f, Height = 1f, RadialSegments = 6, Rings = 0 };
    static readonly StandardMaterial3D look = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(6f, 3.6f, 1.6f),
        DisableReceiveShadows = true,
    };

    readonly Vector3 way;
    readonly float speed;
    Vector3 begun;
    CollisionObject3D met;
    float gone, end;

    /// <summary>Initializes a new instance of the <see cref="Tracer"/> class, unseen until its bullet flies.</summary>
    /// <param name="flies">The way its bullet goes and how fast, m/s.</param>
    public Tracer(Vector3 flies)
    {
        (way, speed) = (flies.Normalized(), flies.Length());
        (Mesh, MaterialOverride, CastShadow, TopLevel, Visible, PhysicsInterpolationMode) = (streak, look, ShadowCastingSetting.Off, true, false, PhysicsInterpolationModeEnum.Off);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        begun = GetParent<Node3D>().GlobalPosition;
        LookFrom(0f);
    }

    // What it meets next, from so far on.
    void LookFrom(float from)
    {
        var body = GetParent<RigidBody3D>();
        var start = begun + way * from;
        var spared = body.GetCollisionExceptions();
        var without = new Godot.Collections.Array<Rid> { body.GetRid() };
        foreach (var one in spared) without.Add(one.GetRid());
        using var ask = PhysicsRayQueryParameters3D.Create(start, begun + way * Far, uint.MaxValue, without);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ask);
        met = hit.Count > 0 ? hit["collider"].As<CollisionObject3D>() : null;
        end = hit.Count > 0 ? begun.DistanceTo(hit["position"].AsVector3()) : Far;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        gone += speed * (float)delta;
        while (gone >= end)
        {
            if (end >= Far - Beyond || !GoesOn())
            {
                Visible = false;
                SetProcess(false);
                return;
            }

            LookFrom(end + Beyond);
        }

        float length = Mathf.Min(Longest, gone);
        Visible = length > 0.3f && speed > Slowest;
        if (Visible) GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)).ScaledLocal(new Vector3(1f, length, 1f)), begun + way * (gone - length / 2f));
    }

    // Only if what it met has given way, and it flies on as it came.
    bool GoesOn()
    {
        bool gaveWay = met != null && (!IsInstanceValid(met) || !met.IsInsideTree() || met.CollisionLayer == 0);
        var now = GetParent<RigidBody3D>().LinearVelocity;
        return gaveWay && now.Length() > Slowest && now.Normalized().Dot(way) > Straight;
    }
}
