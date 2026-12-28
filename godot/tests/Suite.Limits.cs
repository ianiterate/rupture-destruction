using System;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What holds for the whole scene: how much moves at once, what light rubble meets, and what a camera has left behind.</content>
public partial class Suite
{
    RuptureLimits Limits(params (string name, Variant value)[] set)
    {
        var limits = new RuptureLimits();
        foreach (var (name, value) in set) limits.Set(name, value);
        AddChild(limits);
        return limits;
    }

    /// <summary>With a limit only so many parts move at once; without the node the usual limit holds again.</summary>
    [Test]
    public async Task LimitsHoldAndEndWithTheNode()
    {
        Ground();
        var limits = Limits(("max_bodies", 8));
        var frame = Stand(Frame(3));
        await Steps(5);
        CutColumns(frame);
        int most = 0;
        for (int i = 0; i < 150; i++)
        {
            await Steps(1);
            int small = 0;
            foreach (var body in frame.Live.bodies.all) if (body.active && !body.frozen && !body.Large) small++;
            most = Math.Max(most, small);
        }
        Check(most is > 0 and <= 8, $"no more than 8 move: {most}");
        limits.Free();
        Check(RuptureLimits.BodyLimit == 1200, $"the usual limit is back: {RuptureLimits.BodyLimit}");
    }

    /// <summary>A vehicle drives through light rubble, and still stands on what is heavy and on the ground.</summary>
    [Test]
    public async Task VehiclesGoThroughLightRubble()
    {
        Ground();
        Limits().VehicleLayer = 3;
        var car = Ball(new Vector3(20f, 2f, 0f), Vector3.Zero, 500f);
        car.CollisionLayer = 1u << 2;
        var frame = Stand(Frame());
        await Steps(5);
        Check(RuptureManager.LayerFor(100f, false) == UnityEngine.Layers.Debris && RuptureManager.LayerFor(300f, false) == 0, "light rubble has a layer of its own, heavy has not");
        Check((car.CollisionMask & (1u << UnityEngine.Layers.Debris)) == 0u, "the vehicle does not meet it");
        Check((car.CollisionMask & (1u << UnityEngine.Layers.Pieces)) != 0u, "it meets the building");
        CutColumns(frame);
        await Steps(150);
        int light = 0;
        foreach (var body in frame.Live.bodies.all) if (body.active && body.gameObject.layer == UnityEngine.Layers.Debris) light++;
        Check(light > 0, "some of the rubble is light");
        Check(car.Position.Y > 0.3f, $"the vehicle stands on the ground: {car.Position.Y}");
    }

    /// <summary>With Rubble Mass light pieces do not meet one another, and come to rest in the same place; without it they do.</summary>
    [Test]
    public static void LightRubbleIsOnItsOwnLayer()
    {
        UnityEngine.Physics.IgnoreLayerCollision(UnityEngine.Layers.Rubble, UnityEngine.Layers.Rubble, true);
        var made = new UnityEngine.GameObject("Light") { layer = UnityEngine.Layers.Rubble };
        var host = made.AddComponent<UnityEngine.Rigidbody>().host;
        Check(PhysicsServer3D.BodyGetCollisionLayer(host.rid) == 1u << UnityEngine.Layers.Rubble, "it is on that layer only");
        Check((PhysicsServer3D.BodyGetCollisionMask(host.rid) & (1u << UnityEngine.Layers.Rubble)) == 0u, "and does not meet it");
        UnityEngine.Physics.IgnoreLayerCollision(UnityEngine.Layers.Rubble, UnityEngine.Layers.Rubble, false);
        Check(PhysicsServer3D.BodyGetCollisionMask(host.rid) == uint.MaxValue, "it meets everything again");
        UnityEngine.Object.Destroy(made);
    }

    /// <summary>What the camera has left behind stops in its fall, and goes on when the camera turns round.</summary>
    [Test]
    public async Task WhatIsBehindTheCameraIsHeld()
    {
        Ground();
        var eye = new Camera3D { Position = new Vector3(0f, 20f, 60f), Current = true };
        AddChild(eye);
        eye.LookAt(new Vector3(0f, 5f, 0f));
        var limits = Limits(("freeze_behind", true), ("behind_time", 0.1f), ("behind_distance", 2f));
        limits.BehindCamera = eye;
        var frame = Stand(Frame(3));
        await Steps(5);
        CutColumns(frame);
        await Steps(10);
        Check(limits.HeldBehind == 0, "nothing is held in view");
        eye.RotateY(Mathf.Pi);
        await Steps(20);
        int held = limits.HeldBehind;
        Check(held > 0, "it is held out of view");
        eye.RotateY(Mathf.Pi);
        await Steps(3);
        Check(limits.HeldBehind == 0, $"and goes on in view: {held} were held");
    }

    /// <summary>With Adapt Bodies the limit goes down while the physics takes too long.</summary>
    [Test]
    public async Task LimitFollowsTheFrameTime()
    {
        Ground();
        var limits = Limits(("adapt_bodies", true), ("fewest_bodies", 1), ("physics_share", 0.05f), ("frame_rate_to_keep", 5000f));
        var frame = Stand(Frame(3));
        await Steps(5);
        CutColumns(frame);
        int lowest = 1200;
        for (int i = 0; i < 100; i++) { await Steps(1); lowest = Math.Min(lowest, RuptureLimits.BodyLimit); }
        Check(limits.PhysicsMs > 0f, "the physics is timed");
        Check(lowest < 1200, $"the limit went down: {lowest}");
        limits.Set("adapt_bodies", false);
        await Steps(2);
        Check(RuptureLimits.BodyLimit == 1200, "and is back without it");
    }

    /// <summary>...and also while whole frames are too long and the physics is within its share: a loose part costs drawing too.</summary>
    [Test]
    public async Task LimitFollowsTheWholeFrame()
    {
        Ground();
        var limits = Limits(("adapt_bodies", true), ("fewest_bodies", 0), ("physics_share", 1f), ("frame_rate_to_keep", 100f));
        var frame = Stand(Frame(3));
        await Steps(100);
        Check(RuptureLimits.BodyLimit == 1200, $"nothing is loose, so the limit stays: {RuptureLimits.BodyLimit}");
        CutColumns(frame);
        int lowest = 1200;
        for (int i = 0; i < 150; i++) { await Steps(1); lowest = Math.Min(lowest, RuptureLimits.BodyLimit); }
        Check(limits.FrameMs > 11.5f, $"frames of 20 ms where 10 are allowed: {limits.FrameMs}");
        Check(limits.PhysicsMs < 10f, $"the physics is within its share: {limits.PhysicsMs}");
        Check(lowest < 1200, $"the limit went down: {lowest}");
    }

    /// <summary>Under load the game slows down rather than run more steps: so many a frame, and the project's own number once the node is gone.</summary>
    [Test]
    public async Task StepsAFrameAreHeldDown()
    {
        int own = Engine.MaxPhysicsStepsPerFrame;
        var limits = Limits(("max_steps_per_frame", 3));
        await Steps(3);
        Check(Engine.MaxPhysicsStepsPerFrame == 3, $"three: {Engine.MaxPhysicsStepsPerFrame}");
        limits.Free();
        Check(Engine.MaxPhysicsStepsPerFrame == own, $"and as it was: {own}, {Engine.MaxPhysicsStepsPerFrame}");
    }
}
