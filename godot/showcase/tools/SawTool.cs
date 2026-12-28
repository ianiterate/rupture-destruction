using Godot;

namespace Rupture.Showcase;

/// <summary>A circular saw that goes into what the mouse points at while the button is held.</summary>
public partial class SawTool : HandTool
{
    const float Radius = 1f, Feed = 2.6f, Back = 0.35f;     // m, m/s, m

    static readonly float[] tilts = [Mathf.DegToRad(38f), 0f, Mathf.Pi / 2f];      // (sloped, what is cut slides off)

    readonly RuptureSaw saw = new() { Name = "Saw", Size = new Vector3(2f * Radius, 0.03f, 2f * Radius), Enabled = false, Visible = false };
    readonly MeshInstance3D disc = new();
    readonly Hum spins = new("saw_spin", 0.45f), cuts = new("saw_cut", 0.6f);
    Vector3 way, home;
    float into, off;
    int tilt;
    bool runs;

    /// <inheritdoc />
    internal override string Title => "Saw";

    /// <inheritdoc />
    internal override string Hint => "Hold: saw in, and move it sideways. E: turn the blade";

    /// <inheritdoc />
    protected override GodotObject Works => saw;

    /// <inheritdoc />
    protected override string[] First => ["kerf_width", "push_apart", "cut_on_leaving", "thinnest_part", "strike_energy"];

    /// <inheritdoc />
    public override void _Ready()
    {
        saw.Set("plane_axis", (int)BladeAxis.Y);
        disc.Mesh = SawMesh.Make(Radius, 0.024f);
        (saw.PhysicsInterpolationMode, disc.PhysicsInterpolationMode) = (PhysicsInterpolationModeEnum.On, PhysicsInterpolationModeEnum.Off);
        saw.AddChild(disc);
        foreach (var one in new Node[] { spins, cuts }) saw.AddChild(one);
        AddChild(saw);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        (runs, way, into) = (true, aim.Flat, -Radius - Back);
        off = (aim.Point - aim.From).Dot(way);
        home = aim.Point;
        Place(aim);
        saw.ResetPhysicsInterpolation();
        saw.Visible = saw.Enabled = true;
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        into = Mathf.Min(into + Feed * step, 14f);
        bool bites = into > -Radius && aim.Met;
        (spins.Strength, cuts.Strength) = (bites ? 0.3f : 1f, bites ? 1f : 0f);
        Place(aim);
    }

    // Where the mouse points, as far off as what it was pressed on; and from there on inward.
    void Place(in Aim aim)
    {
        float forward = aim.Way.Dot(way);
        var at = forward > 0.05f ? aim.From + aim.Way * (off / forward) : home;
        at.Y = Mathf.Max(at.Y, 0.08f);
        saw.GlobalPosition = at + way * into;
        saw.GlobalBasis = new Basis(way, tilts[tilt]);
    }

    /// <inheritdoc />
    internal override void Turn() => tilt = (tilt + 1) % tilts.Length;

    /// <inheritdoc />
    internal override void Let()
    {
        runs = saw.Visible = saw.Enabled = false;
        spins.Strength = cuts.Strength = 0f;
    }

    /// <inheritdoc />
    public override void _Process(double delta) { if (runs) disc.RotateY((float)delta * 38f); }
}
