using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The camera. It circles a point of the bay it is at: the right mouse button turns it, the wheel brings it nearer, and W, A, S and D or the
/// middle button move the point along the floor. From one bay to the next it flies.
/// </summary>
public partial class Eye : Camera3D
{
    const float Turn = 0.22f, Walk = 0.55f, Smooth = 9f, Flight = 1.7f;     // degrees a pixel, distances a second, a second, s
    const float Lowest = 0.35f, Nearest = 2.2f, Farthest = 38f;            // m
    const float Sees = 40f;         // degrees, from top to bottom
    const float Quaked = 0.03f;     // m for each m/s2 of the ground

    const float Down = -12f, Up = 84f;      // degrees: how far it looks up from below, and down from above
    const float Step = 0.9f;        // of how far off it is, for each notch of the wheel
    const float Aside = 12f, Behind = -14f, Before = 16f;       // m from the middle of its bay: no farther along the floor

    View home, want, now;
    Transform3D place = Transform3D.Identity, left;
    float flown = 1f, shake;
    double clock;

    /// <summary>Whether the keys and the mouse move it.</summary>
    internal bool Follows { get; set; } = true;

    /// <summary>The drives of the title; null: it is with a chapter.</summary>
    internal Stroll Strolls { get; set; }

    /// <summary>What it goes behind, with +Z as its front; null: it stays in its bay.</summary>
    internal Node3D Rides { get; set; }

    /// <summary>Whoever walks through the hall sees with it; null: nobody does.</summary>
    internal Walker Walker { get; set; }

    /// <summary>Whether it is on its way to another bay.</summary>
    internal bool Flies => flown < 1f;

    /// <summary>How it looks at the bay now.</summary>
    internal View Now => now;

    /// <inheritdoc />
    public override void _Ready() => (Fov, Near, Far, ProcessPriority) = (Sees, 0.05f, 260f, 900);

    /// <summary>Goes to a bay.</summary>
    /// <param name="bay">Where that is.</param>
    /// <param name="view">How it is looked at.</param>
    /// <param name="fly">Flies there; else it is there at once.</param>
    internal void Go(Transform3D bay, View view, bool fly)
    {
        left = GlobalTransform;
        (place, home, want, now) = (bay, view, view, view);
        flown = fly ? 0f : 1f;
    }

    /// <summary>Back to how the chapter shows it.</summary>
    internal void Home()
    {
        want = home;
        Walker?.Home();
    }

    /// <summary>Looks at the bay another way.</summary>
    internal void Look(View view) => want = view;

    /// <summary>Something heavy came down, or went off: it shakes.</summary>
    /// <param name="how">0 not at all, 1 as hard as it does.</param>
    internal void Shake(float how) => shake = Mathf.Min(1f, shake + how);

    /// <summary>Turns, or brings nearer: what the mouse does.</summary>
    /// <param name="input">What it did.</param>
    /// <returns>Whether that was for the camera.</returns>
    internal bool Take(InputEvent input)
    {
        if (!Follows || Walker != null) return false;
        if (input is InputEventMouseMotion move && (move.ButtonMask & MouseButtonMask.Right) != 0)
        {
            want = want with { Yaw = want.Yaw - move.Relative.X * Turn, Pitch = Mathf.Clamp(want.Pitch + move.Relative.Y * Turn, Down, Up) };
            return true;
        }

        if (input is InputEventMouseMotion drag && (drag.ButtonMask & MouseButtonMask.Middle) != 0)
        {
            Move(new Vector3(-drag.Relative.X, 0f, -drag.Relative.Y) * (want.Distance * 0.0011f));
            return true;
        }

        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel) return false;
        Nearer(wheel.ButtonIndex == MouseButton.WheelUp ? Step : 1f / Step);
        return true;
    }

    /// <summary>Brings it nearer or farther.</summary>
    /// <param name="share">Of how far off it is.</param>
    internal void Nearer(float share) => want = want with { Distance = Mathf.Clamp(want.Distance * share, Nearest, Farthest) };

    // Along the floor, as the camera is turned. It keeps to its bay.
    void Move(Vector3 by)
    {
        var at = want.At + by.Rotated(Vector3.Up, Mathf.DegToRad(want.Yaw));
        want = want with { At = new Vector3(Mathf.Clamp(at.X, -Aside, Aside), at.Y, Mathf.Clamp(at.Z, Behind, Before)) };
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float time = (float)Clock.Real(delta);
        clock += time;
        // (Whoever walks sees more to the sides.)
        float sees = Walker != null && Strolls == null ? Walker.Sees : Sees;
        Fov = Flies ? Mathf.Lerp(Fov, sees, flown * flown) : sees;
        if (Strolls != null) { GlobalTransform = Strolls.Eye; return; }
        var there = Goes(time);
        shake = Mathf.MoveToward(shake, 0f, time * 1.6f);
        // (It stands on the ground too, and an earthquake takes it along: a few times as far as it would, or nobody saw it from here.)
        there.Origin -= RuptureZone.ShakingAt(Walker != null ? there.Origin : place * now.At) * Quaked;
        GlobalTransform = there * Shaken();
    }

    Transform3D Goes(float time)
    {
        if (Walker != null && !Flies) return Walker.Sight;
        if (Rides != null) Trail(time);
        else if (Walker == null && Follows && GetViewport().GuiGetFocusOwner() is not LineEdit) Walks(time);
        float share = 1f - Mathf.Exp(-Smooth * time);
        now = new View(now.At.Lerp(want.At, share), Mathf.Lerp(now.Yaw, want.Yaw, share), Mathf.Lerp(now.Pitch, want.Pitch, share), Mathf.Lerp(now.Distance, want.Distance, share));
        var there = Walker?.Sight ?? Placed(now);
        if (!Flies) return there;
        flown = Mathf.Min(1f, flown + time / Flight);
        return Route.Between(left, there, flown * flown * flown * (flown * (flown * 6f - 15f) + 10f));
    }

    // Behind what is driven, and a little to where it turns.
    void Trail(float time)
    {
        var at = place.AffineInverse() * Rides.GetGlobalTransformInterpolated();
        var ahead = at.Basis.Z;
        float yaw = Mathf.RadToDeg(Mathf.Atan2(-ahead.X, -ahead.Z)), turn = Mathf.Wrap(yaw - want.Yaw, -180f, 180f);
        want = new View(at.Origin + Vector3.Up * 1.9f, want.Yaw + turn * (1f - Mathf.Exp(-2.6f * time)), Mathf.Clamp(want.Pitch, 6f, 50f), Mathf.Clamp(want.Distance, 7f, 15f));
    }

    void Walks(float time)
    {
        var way = new Vector3(Held(Key.D) - Held(Key.A), 0f, Held(Key.S) - Held(Key.W));
        if (way != Vector3.Zero) Move(way.Normalized() * (want.Distance * Walk * time));
        float turn = Held(Key.Right) - Held(Key.Left), tilt = Held(Key.Up) - Held(Key.Down);
        if (turn != 0f || tilt != 0f) want = want with { Yaw = want.Yaw + turn * 70f * time, Pitch = Mathf.Clamp(want.Pitch + tilt * 40f * time, Down, Up) };
    }

    static float Held(Key key) => Input.IsKeyPressed(key) ? 1f : 0f;

    // It stays in the hall and over its floor.
    Transform3D Placed(View view)
    {
        var from = place * view.Eye;
        const float room = 1.2f;
        var (west, east) = Hall.Room(place.Origin.X);
        from = new Vector3(Mathf.Clamp(from.X, west + room, east - room), Mathf.Clamp(from.Y, Lowest, Hall.High - 3.6f), Mathf.Clamp(from.Z, -Hall.Deep / 2f + room, Hall.Deep / 2f - room));
        var to = place * view.At;
        return from.IsEqualApprox(to) ? new Transform3D(place.Basis, from) : new Transform3D(Basis.LookingAt(to - from), from);
    }

    Transform3D Shaken()
    {
        float how = shake * shake * 0.012f, t = (float)clock;
        return new Transform3D(Basis.FromEuler(new Vector3(Mathf.Sin(t * 47f) + Mathf.Sin(t * 31f), Mathf.Sin(t * 41f) + Mathf.Sin(t * 27f), 0.5f * Mathf.Sin(t * 37f)) * how), Vector3.Zero);
    }
}
