using System;
using Godot;
using PS = Godot.PhysicsServer3D;

namespace Rupture.Showcase;

/// <summary>
/// Someone who walks through the hall and sees it with their own eyes: the mouse turns the head, W, A, S and D walk, Shift runs. It goes by the time
/// on the wall, so one can walk round in what stands still.
/// </summary>
public partial class Walker : CharacterBody3D
{
    /// <summary>How much the eyes see from top to bottom, and how much when they look closely, degrees.</summary>
    internal const float Wide = 60f, Close = 24f;

    const float Walks = 3.6f, Runs = 7f, Gathers = 40f;         // m/s, m/s, m/s2
    const float Tall = 1.8f, Eyes = 1.68f, Round = 0.32f;       // m
    const float Turns = 0.09f;                                  // degrees a pixel
    const float Stride = 1.5f;                                  // m, walking; longer at a run
    const float Steps = 0.4f, Steepest = 55f;                   // m, degrees: what a foot goes up
    const float Kicks = 60f;                                    // N, on what lies in the way

    readonly CapsuleShape3D body = new() { Radius = Round, Height = Tall };
    readonly CollisionShape3D solid = new() { Position = Vector3.Up * (Tall / 2f + 0.02f) };
    Vector3 pace;
    Vector2 looks, kick;        // degrees: to the right, and up
    Vector3? led;
    Transform3D home;
    float since;                // m walked since the last step
    float foot;                 // how high the eyes take the floor to be: a step up does not throw them up at once

    /// <summary>Where the eyes are, and which way they look.</summary>
    internal Transform3D Sight => new(Basis.FromEuler(new Vector3(Mathf.DegToRad(looks.Y + kick.Y), -Mathf.DegToRad(looks.X + kick.X), 0f)), GlobalPosition with { Y = foot + Eyes });

    /// <summary>How much they see from top to bottom, degrees.</summary>
    internal float Sees { get; private set; } = Wide;

    /// <summary>Whether they look closely, over the sights of the gun.</summary>
    internal bool Aims { get; set; }

    /// <summary>Whether the keys are theirs now: nothing is typed, and no menu is open.</summary>
    internal bool Follows { get; set; } = true;

    /// <summary>Whether they are there. Nobody walks through a chapter that is not played.</summary>
    internal bool Here
    {
        get => !solid.Disabled;
        set => Be(value);
    }

    void Be(bool there)
    {
        solid.Disabled = !there;
        SetProcess(there);
    }

    /// <summary>How fast they go, 0 to 1 for a run.</summary>
    internal float Pace => new Vector2(pace.X, pace.Z).Length() / Runs;

    /// <summary>A foot comes down: how hard, 0 to 1.</summary>
    internal event Action<float> Stepped;

    /// <inheritdoc />
    public override void _Ready()
    {
        solid.Shape = body;
        AddChild(solid);
        home = GlobalTransform;
        (ProcessMode, PhysicsInterpolationMode) = (ProcessModeEnum.Always, PhysicsInterpolationModeEnum.Off);
        // (What falls or slides under a foot does not take it along.)
        (FloorMaxAngle, FloorSnapLength, SafeMargin, PlatformFloorLayers, PlatformWallLayers) = (Mathf.DegToRad(Steepest), 0.3f, 0.02f, 0, 0);
        Home();
    }

    /// <summary>Back to where they stood first.</summary>
    internal void Home()
    {
        (pace, kick, led, Aims, Sees) = (Vector3.Zero, Vector2.Zero, null, false, Wide);
        looks = new Vector2(-Mathf.RadToDeg(home.Basis.GetEuler().Y), 0f);
        GlobalPosition = home.Origin;
        foot = home.Origin.Y;
    }

    /// <summary>Everything stands again: whoever was where a wall is now goes back to the line.</summary>
    internal void MakeRoom()
    {
        using var shape = new CapsuleShape3D { Radius = Round * 0.9f, Height = Tall - 0.5f };
        using var ask = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, GlobalPosition + Vector3.Up * (0.25f + Tall / 2f)), CollisionMask = uint.MaxValue, Exclude = [GetRid()] };
        if (GetWorld3D().DirectSpaceState.IntersectShape(ask, 1).Count > 0) Home();
    }

    /// <summary>Turns the head.</summary>
    /// <param name="moved">How far the mouse went, pixels.</param>
    internal void Look(Vector2 moved)
    {
        led = null;
        Turn(new Vector2(moved.X, -moved.Y) * (Turns * Sees / Wide));
    }

    void Turn(Vector2 by) => looks = new Vector2(looks.X + by.X, Mathf.Clamp(looks.Y + by.Y, -80f, 80f));

    /// <summary>Has them look at something, for a film.</summary>
    /// <param name="there">What, in the world.</param>
    internal void LookTo(Vector3 there) => led = there;

    /// <summary>Throws the view up, as a gun does. It comes down by itself.</summary>
    /// <param name="degrees">To the right, and up.</param>
    internal void Kick(Vector2 degrees) => kick += degrees;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float time = (float)Clock.Real(delta);
        if (led is { } there) Lead(there, time);
        kick = kick.Lerp(Vector2.Zero, 1f - Mathf.Exp(-9f * time));
        Sees = Mathf.Lerp(Sees, Aims ? Close : Wide, 1f - Mathf.Exp(-14f * time));
        if (delta > 0.0) Walk(time, (float)delta);
        foot = Mathf.Clamp(Mathf.Lerp(foot, GlobalPosition.Y, 1f - Mathf.Exp(-16f * time)), GlobalPosition.Y - 0.5f, GlobalPosition.Y + 0.5f);
    }

    void Lead(Vector3 there, float time)
    {
        var way = there - Sight.Origin;
        var to = new Vector2(Mathf.Atan2(way.X, -way.Z), Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length())) * (180f / Mathf.Pi);
        Turn(new Vector2(Mathf.Wrap(to.X - looks.X, -180f, 180f), to.Y - looks.Y) * (1f - Mathf.Exp(-6f * time)));
    }

    float Held(Key key, Key other) => Follows && (Input.IsKeyPressed(key) || Input.IsKeyPressed(other)) ? 1f : 0f;

    void Walk(float time, float delta)
    {
        var way = new Vector3(Held(Key.D, Key.Right) - Held(Key.A, Key.Left), 0f, Held(Key.S, Key.Down) - Held(Key.W, Key.Up));
        var wanted = way.LimitLength().Rotated(Vector3.Up, -Mathf.DegToRad(looks.X)) * (Follows && Input.IsKeyPressed(Key.Shift) ? Runs : Walks);
        var level = new Vector3(pace.X, 0f, pace.Z).MoveToward(wanted, Gathers * time);
        bool stood = IsOnFloor();
        pace = level with { Y = stood ? 0f : pace.Y + GetGravity().Y * time };
        var was = GlobalPosition;
        // (The body moves by the time of the scene, which may be slow; whoever walks goes by the clock on the wall.)
        if (!stood || !Climbs(level * time))
        {
            Velocity = pace * (time / delta);
            MoveAndSlide();
            Push(time);
        }

        since += IsOnFloor() ? was.DistanceTo(GlobalPosition) : 0f;
        if (since < Stride * (1f + Pace * 0.5f)) return;
        since = 0f;
        Stepped?.Invoke(Pace);
    }

    // Up a step that is in the way: over its edge, ahead, and down onto it.
    bool Climbs(Vector3 ahead)
    {
        if (ahead.LengthSquared() < 1e-8f || !TestMove(GlobalTransform, ahead) || TestMove(GlobalTransform, Vector3.Up * Steps)) return false;
        // (A little farther than it would have gone, or its round foot would slide off the edge again.)
        var over = ahead.Normalized() * Mathf.Max(ahead.Length(), 0.12f);
        var up = GlobalTransform.Translated(Vector3.Up * Steps);
        if (TestMove(up, over)) return false;
        up = up.Translated(over);
        using var met = new KinematicCollision3D();
        if (!TestMove(up, Vector3.Down * Steps, met) || met.GetNormal().Y < Mathf.Cos(FloorMaxAngle)) return false;
        GlobalPosition = up.Origin + met.GetTravel();
        return true;
    }

    // Rubble gives way to a foot; what is heavy hardly does.
    void Push(float time)
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            using var met = GetSlideCollision(i);
            var other = met.GetColliderRid();
            if (met.GetNormal().Y > 0.7f || !other.IsValid || PS.BodyGetMode(other) != PS.BodyMode.Rigid) continue;
            var middle = PS.BodyGetState(other, PS.BodyState.Transform).AsTransform3D().Origin;
            PS.BodyApplyImpulse(other, -met.GetNormal() * (Kicks * time), met.GetPosition() - middle);
        }
    }
}
