using Godot;

namespace Rupture.Showcase;

/// <summary>
/// A circular saw. It is shown before what the mouse points at; held, it goes in there and follows the mouse, turned the way it is drawn,
/// and always as deep. The wheel sets how deep.
/// </summary>
public partial class SawTool : HandTool
{
    const float Radius = 1f, Before = -Radius - 0.12f;                              // m; the middle of the blade, from the surface inward
    const float Bite = 0.25f, Notch = 0.35f, Out = -0.7f, Deepest = 8f;             // m
    const float Feed = 3.2f, Follows = 9f, Fastest = 5f, Turns = 4.5f;              // m/s, a second, m/s, rad/s
    const float Corner = 0.15f, Waits = 0.5f;                                       // s
    const float Trail = 0.35f, Straight = 0.12f;                                    // m, rad

    static readonly float[] tilts = [Mathf.DegToRad(-38f), 0f, Mathf.Pi / 2f];      // (sloped, what is cut slides off)

    readonly RuptureSaw saw = new() { Name = "Saw", Size = new Vector3(2f * Radius, 0.03f, 2f * Radius), Enabled = false, Visible = false };
    readonly MeshInstance3D disc = new();
    readonly SphereShape3D round = new() { Radius = Radius * 0.9f };
    readonly Hum spins = new("saw_spin", 0.45f), cuts = new("saw_cut", 0.6f);
    Vector3 way, spot, at;      // the way in; the surface where it was pressed; where the blade is on that surface
    float into, deep, angle, other;     // (other: for how long the mouse has been on a wall that faces another way, s)
    int tilt;
    Vector3 behind;             // a little way back along the line that is drawn
    float held;                 // how long it has been in there without being drawn along, s
    bool runs, found;           // (found: it was pressed on, or drawn over, something it can cut)

    /// <inheritdoc />
    internal override string Title => "Saw";

    /// <inheritdoc />
    internal override string Hint => "Hold and draw the cut. Wheel while you hold: deeper or less deep. E: turn the blade";

    /// <inheritdoc />
    protected override GodotObject Works => saw;

    /// <inheritdoc />
    protected override string[] First => ["kerf_width", "push_apart", "cut_on_leaving", "thinnest_part", "strike_energy", "whole_pieces"];

    /// <inheritdoc />
    public override void _Ready()
    {
        saw.Set("plane_axis", (int)BladeAxis.Y);
        saw.Set("kerf_width", 0.05f);
        disc.Mesh = SawMesh.Make(Radius, 0.024f);
        (saw.PhysicsInterpolationMode, disc.PhysicsInterpolationMode) = (PhysicsInterpolationModeEnum.On, PhysicsInterpolationModeEnum.Off);
        saw.AddChild(disc);
        foreach (var one in new Node[] { spins, cuts }) saw.AddChild(one);
        AddChild(saw);
    }

    /// <inheritdoc />
    internal override void Point(in Aim aim)
    {
        if (runs) return;
        bool there = saw.Visible;
        saw.Visible = aim.Met;
        Lay(aim);
        Place();
        if (!there) saw.ResetPhysicsInterpolation();
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        Lay(aim);
        deep = Bite;
        found = Cuts(aim);
        Place();
        saw.ResetPhysicsInterpolation();
        runs = saw.Visible = true;
        (behind, held) = (at, 0f);
    }

    // Before what the mouse points at, square to a wall, else to the view.
    void Lay(in Aim aim)
    {
        (way, spot, other) = (Wall(aim) ?? aim.Flat, aim.Point, 0f);
        // Beside what stands here it is no farther off than that, and not at the back of the hall.
        float far = (In.GlobalPosition - aim.From).Dot(way) / aim.Way.Dot(way);
        if (!Cuts(aim) && far > 0f && far < aim.Point.DistanceTo(aim.From)) spot = aim.From + aim.Way * far;
        at = spot;
        (into, angle) = (Before, tilts[tilt]);
    }

    // The way into the wall the mouse points at. Null: it is on no wall, or sees it too much from the side.
    static Vector3? Wall(in Aim aim)
    {
        var inward = -(aim.Side with { Y = 0f });
        return Cuts(aim) && inward.Length() > 0.8f && inward.Normalized().Dot(aim.Way) > 0.4f ? inward.Normalized() : null;
    }

    // (Loose parts are no node of their own: they are what is not fixed.)
    static bool Cuts(Rid body) => RuptureObject.Of(body) != null || RuptureBuilding.Of(body) != null || PhysicsServer3D.BodyGetMode(body) != PhysicsServer3D.BodyMode.Static;

    static bool Cuts(in Aim aim) => aim.Met && Cuts(aim.Body);

    // Whether it has left the wall it was in. (In a hole it made there is still wall round it.)
    bool Hangs()
    {
        using var ask = new PhysicsShapeQueryParameters3D { Shape = round, Transform = new Transform3D(Basis.Identity, at), CollisionMask = uint.MaxValue };
        foreach (var one in GetWorld3D().DirectSpaceState.IntersectShape(ask, 64)) if (Cuts(one["rid"].AsRid())) return false;
        return true;
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        // Pressed beside something, it goes in there once it is drawn over it. Drawn round a corner, it goes into the next wall.
        other = Wall(aim) is { } next && next.Dot(way) < 0.5f ? other + step : 0f;
        if ((!found && Cuts(aim)) || (other > Corner && Hangs()))
        {
            float was = angle;
            var from = at;
            bool corner = found;
            Lay(aim);
            (found, angle) = (true, was);
            if (corner) at = from + way * (spot - from).Dot(way);        // (it begins at the corner, and leaves nothing out)
            Place();
            saw.ResetPhysicsInterpolation();
            behind = at;
        }

        // It comes after the mouse, no faster than it can cut.
        float forward = aim.Way.Dot(way);
        var to = forward > 0.1f ? aim.From + aim.Way * ((spot - aim.From).Dot(way) / forward) : at;
        var moved = ((to - at) * (1f - Mathf.Exp(-Follows * step))).LimitLength(Fastest * step);
        at += moved;
        into = Mathf.MoveToward(into, deep, Feed * step);
        Lean(moved, step);
        bool bites = into > -Radius && aim.Met;
        (spins.Strength, cuts.Strength) = (bites ? 0.3f : 1f, bites ? 1f : 0f);
        Place();
    }

    // The blade turns the way it is drawn: a saw cuts along itself. (Either way round is the same.) It cuts once it is turned so, or when
    // it is only held there, so that the first cut is on the line as well.
    void Lean(Vector3 moved, float step)
    {
        var drawn = at - behind;
        if (drawn.Length() > Trail) behind = at - drawn.Normalized() * Trail;
        float left = 0f;
        if (drawn.Length() > 0.05f)
        {
            float along = Vector3.Up.Cross(way).SignedAngleTo(drawn, way);
            left = Mathf.PosMod(along - angle + Mathf.Pi / 2f, Mathf.Pi) - Mathf.Pi / 2f;
            angle += Mathf.Clamp(left, -Turns * step, Turns * step);
        }

        held = moved.Length() < 0.1f * step ? held + step : 0f;
        if (held > Waits || (drawn.Length() > 0.1f && Mathf.Abs(left) < Straight)) saw.Enabled = true;
    }

    void Place()
    {
        var middle = at + way * into;
        middle.Y = Mathf.Max(middle.Y, 0.08f);
        saw.GlobalTransform = new Transform3D(new Basis(way, angle), middle);
    }

    /// <inheritdoc />
    internal override bool Wheel(int by)
    {
        deep = Mathf.Clamp(deep + by * Notch, Out, Deepest);
        return true;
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
    internal override void Away() => saw.Visible = false;

    /// <inheritdoc />
    public override void _Process(double delta) { if (runs) disc.RotateY((float)delta * 38f); }
}
