using Godot;

namespace Rupture.Showcase;

/// <summary>A wheel dozer that is driven with the keys. It breaks what it runs into by its own weight and speed. Its front is +Z.</summary>
public partial class Truck : VehicleBody3D
{
    const float Sharpest = 0.52f, Wheel = 0.66f, Settle = 0.62f;       // rad, m, of the way a second

    static readonly Vector3[] corners = [new(-1.12f, 0.95f, 1.45f), new(1.12f, 0.95f, 1.45f), new(-1.12f, 0.95f, -1.45f), new(1.12f, 0.95f, -1.45f)];

    readonly Hum idles = new("engine_idle", 0.4f), pulls = new("engine_drive", 0.55f) { Fade = 0.35f };
    readonly RuptureStriker striker = new() { Name = "Striker", Vehicle = true };

    /// <summary>What it is set to.</summary>
    internal TruckTool By { get; init; }

    /// <summary>It is left: its engine stops.</summary>
    internal void Park()
    {
        Drive(0f, 0f, 1f);
        idles.Strength = pulls.Strength = 0f;
    }

    /// <summary>How fast it goes forwards, m/s.</summary>
    internal float Pace => LinearVelocity.Dot(GlobalBasis.Z);

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "Truck";
        Mass = By.Mass;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        (striker.DrivesOver, striker.Headroom) = (By.DrivesOver, By.Headroom);
        (CenterOfMassMode, CenterOfMass) = (CenterOfMassModeEnum.Custom, new Vector3(0f, 0.75f, 0f));
        Hull(new Vector3(0f, 1.25f, -0.35f), new Vector3(2f, 1.2f, 4.2f));
        Hull(new Vector3(0f, 2.25f, 0.1f), new Vector3(1.7f, 1.1f, 1.4f));
        Hull(new Vector3(0f, 0.85f, 2.6f), new Vector3(2.9f, 1.2f, 0.35f));
        TruckLook.Dress(this);
        for (int i = 0; i < corners.Length; i++) Roll(corners[i], i < 2);
        foreach (var one in new Node[] { striker, idles, pulls }) AddChild(one);
    }

    void Hull(Vector3 at, Vector3 size) => AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = at });

    void Roll(Vector3 at, bool steers)
    {
        var wheel = new VehicleWheel3D
        {
            Position = at,
            UseAsTraction = true,
            UseAsSteering = steers,
            WheelRadius = Wheel,
            WheelRestLength = 0.22f,
            SuspensionTravel = 0.25f,
            SuspensionStiffness = 55f,
            SuspensionMaxForce = By.Mass * 40f,
            DampingCompression = 4.2f,
            DampingRelaxation = 6.5f,
            WheelFrictionSlip = 3.2f,
            WheelRollInfluence = 0.08f,
        };
        wheel.AddChild(TruckWheel.Make(Wheel, at.X > 0f));
        AddChild(wheel);
    }

    /// <summary>Drives it, a physics step.</summary>
    /// <param name="ahead">1 full ahead, -1 back.</param>
    /// <param name="aside">1 to its left, -1 to its right.</param>
    /// <param name="step">How long that step is, s.</param>
    internal void Drive(float ahead, float aside, float step)
    {
        float pull = Mathf.Abs(ahead), most = Mathf.Clamp(Mathf.Abs(Pace) / By.TopSpeed, 0f, 1f);
        (idles.Strength, pulls.Strength) = (1f - 0.6f * pull, Mathf.Max(pull * 0.8f, most * 0.6f));
        pulls.PitchScale = Mathf.MoveToward(pulls.PitchScale, 0.8f + 0.45f * most, step);
        float pace = Pace, fast = Mathf.Abs(pace) / By.TopSpeed;
        bool against = ahead * pace < 0f && Mathf.Abs(pace) > 1f;
        Steering = Mathf.MoveToward(Steering, aside * Sharpest * Mathf.Lerp(1f, 0.35f, Mathf.Min(1f, fast)), 1.6f * step);
        EngineForce = against ? 0f : ahead * By.Power * 1000f * Mathf.Clamp(1.2f - fast, 0f, 1f) / corners.Length;
        Brake = against ? By.Mass * 0.02f : ahead == 0f ? By.Mass * 0.0035f : 0f;
        // (It stays on its wheels: rubble under one side does not roll it over.)
        var upright = GlobalBasis.Y.Cross(Vector3.Up);
        ApplyTorque((upright * 9f - new Vector3(AngularVelocity.X, 0f, AngularVelocity.Z) * 2f) * (By.Mass * Settle));
    }
}
