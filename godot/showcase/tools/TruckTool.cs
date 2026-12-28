using Godot;

namespace Rupture.Showcase;

/// <summary>A dozer to drive through all of it, with the camera behind it.</summary>
public partial class TruckTool : HandTool
{
    static readonly Vector3 start = new(0f, 0.1f, 9.4f);

    Truck truck;
    ulong told;

    /// <inheritdoc />
    internal override string Title => "Dozer";

    /// <inheritdoc />
    internal override string Hint => "W A S D: drive. The whole hall is yours";

    /// <inheritdoc />
    protected override string[] First => [nameof(Mass), nameof(Power), nameof(TopSpeed), nameof(DrivesOver), nameof(Headroom)];

    /// <summary>What it weighs, kg.</summary>
    [Export(PropertyHint.Range, "1500,60000,500")]
    [Says("What the dozer weighs, kg. It breaks things by its weight and speed, and loses the speed it gives away. Set when it comes again.")]
    public float Mass { get; set; } = 18000f;

    /// <summary>How hard its engine pushes, kN.</summary>
    [Export(PropertyHint.Range, "20,900,5")]
    [Says("How hard its engine pushes, kN.")]
    public float Power { get; set; } = 170f;

    /// <summary>How fast it goes at most, m/s.</summary>
    [Export(PropertyHint.Range, "4,40,1")]
    [Says("How fast it goes at most, m/s.")]
    public float TopSpeed { get; set; } = 15f;

    /// <summary>What it drives over, m.</summary>
    [Export(PropertyHint.Range, "0,1.5,0.05")]
    [Says("What is lower than this over the bottom of its hull is driven over, m. Set when it comes again.")]
    public float DrivesOver { get; set; } = 0.35f;

    /// <summary>The space it clears over its hull, m.</summary>
    [Export(PropertyHint.Range, "0,2,0.05")]
    [Says("The space it clears over its hull, m, so nothing it drives under is caught on it. Set when it comes again.")]
    public float Headroom { get; set; } = 0.5f;

    /// <inheritdoc />
    internal override void Point(in Aim aim)
    {
        if (truck == null)
        {
            truck = new Truck { By = this, Transform = In.GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.Pi), start) };
            AddChild(truck);
        }

        In.Common.Eye.Rides = truck;
        bool here = GetViewport().GuiGetFocusOwner() is not LineEdit;
        truck.Drive(here ? Down(Key.W) - Down(Key.S) : 0f, here ? Down(Key.A) - Down(Key.D) : 0f, (float)GetPhysicsProcessDeltaTime());
    }

    static float Down(Key key) => Input.IsPhysicalKeyPressed(key) ? 1f : 0f;

    /// <inheritdoc />
    public override void _EnterTree() => RuptureEvents.Struck += Rams;

    /// <inheritdoc />
    public override void _ExitTree() => RuptureEvents.Struck -= Rams;

    // (Its blows are heard when it is the one that struck.)
    void Rams(UnityEngine.Vector3 at, UnityEngine.Vector3 velocity)
    {
        if (truck == null || In.Common.Eye.Rides != truck || truck.GlobalPosition.DistanceTo(new Vector3(at.x, at.y, at.z)) > 5f || Time.GetTicksMsec() - told < 260) return;
        told = Time.GetTicksMsec();
        In.Common.Sounds.Play("ram_impact", truck.GlobalPosition, Mathf.Clamp(velocity.magnitude / 12f, 0.15f, 0.8f));
    }

    /// <inheritdoc />
    internal override void Away()
    {
        if (truck == null) return;
        truck.Park();
        In.Common.Eye.Rides = null;
    }

    /// <inheritdoc />
    internal override void Clear()
    {
        if (truck == null) return;
        In.Common.Eye.Rides = null;
        truck.GetParent()?.RemoveChild(truck);      // (at once, like all that was thrown)
        truck.QueueFree();
        truck = null;
    }
}
