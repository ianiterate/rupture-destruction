using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Fields: zones that act on what is inside them.</content>
public partial class Suite
{
    RigidBody3D Floating(Vector3 at)
    {
        var ball = Ball(at, Vector3.Zero, 10f, false);
        ball.GravityScale = 0f;
        return ball;
    }

    static RuptureZone Zone(FieldShape shape, Vector3 at, float radius, params (string name, Variant value)[] settings)
    {
        var zone = new RuptureZone { Position = at };
        zone.Set("shape", (int)shape);
        zone.Set("radius", radius);
        zone.Set("falloff", (int)BlastFalloff.None);
        foreach (var (name, value) in settings) zone.Set(name, value);
        return zone;
    }

    /// <summary>A wave that is fired reaches what is near first, gives near and far the same push, and is over when it has gone through.</summary>
    [Test]
    public async Task AWaveReachesWhatIsNearFirst()
    {
        var near = Floating(new Vector3(3f, 0f, 0f));
        var far = Floating(new Vector3(0f, 0f, 18f));
        var zone = Zone(FieldShape.Ball, Vector3.Zero, 20f, ("wave_speed", 40f), ("wave_length", 4f), ("outward", 50f), ("from_start", false));
        AddChild(zone);
        await Steps(10);
        Check(!zone.Acting && near.LinearVelocity.Length() < 1e-3f, "it waits until it is fired");
        zone.Fire();
        await Steps(15);        // 0.3 s: its front is at 12 m
        Check(zone.Acting && Mathf.Abs(near.LinearVelocity.X - 5f) < 0.6f, $"the near one has its push: {near.LinearVelocity}");
        Check(far.LinearVelocity.Length() < 1e-3f, $"the far one not yet: {far.LinearVelocity}");
        await Steps(30);
        Check(Mathf.Abs(far.LinearVelocity.Z - 5f) < 0.6f, $"then it has the same: {far.LinearVelocity}");
        Check(!zone.Acting, "and the wave is over");
    }

    /// <summary>A path goes along the nodes under it, also after one of them moved.</summary>
    [Test]
    public async Task APathGoesAlongItsNodes()
    {
        var first = Floating(new Vector3(0f, 0.5f, 5f));
        var second = Floating(new Vector3(6f, 0.5f, 10f));
        var zone = Zone(FieldShape.Path, new Vector3(1f, 0f, 1f), 2f, ("outward", 0f), ("forward", 10f));
        foreach (var at in new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 30f) }) zone.AddChild(new Node3D { Position = at - zone.Position });
        AddChild(zone);
        await Steps(12);
        Check(first.LinearVelocity.Z > 1f && Mathf.Abs(first.LinearVelocity.X) < 0.1f, $"along its first stretch: {first.LinearVelocity}");
        Check(second.LinearVelocity.Length() < 1e-3f, $"this one is not beside it: {second.LinearVelocity}");
        zone.GetChild<Node3D>(2).GlobalPosition = new Vector3(20f, 0f, 10f);
        await Steps(12);
        Check(second.LinearVelocity.X > 1f && Mathf.Abs(second.LinearVelocity.Z) < 0.1f, $"now it is: {second.LinearVelocity}");
    }

    /// <summary>A box pushes along its forward axis, -Z, and the editor draws every shape as large as it is.</summary>
    [Test]
    public async Task AFieldFacesForwardAndIsDrawnAsItIs()
    {
        var ball = Floating(new Vector3(0f, 0f, 3f));
        AddChild(Zone(FieldShape.Box, Vector3.Zero, 10f, ("outward", 0f), ("forward", 10f)));
        await Steps(12);
        Check(ball.LinearVelocity.Z < -1f && Mathf.Abs(ball.LinearVelocity.X) < 0.01f, $"along -Z: {ball.LinearVelocity}");
        foreach (float scale in new[] { 1f, 2f })
        {
            Near(Reach(Tool(Zone(FieldShape.Ball, new Vector3(50f, 0f, 0f), 3f), "lift", 1f, scale), false), 3f, "a ball");
            Near(Reach(Tool(Zone(FieldShape.Box, new Vector3(50f, 0f, 0f), 3f), "size", new Vector3(2f, 4f, 6f), scale), false), new Vector3(1f, 2f, 3f).Length(), "a box");
            Near(Reach(Tool(Zone(FieldShape.Column, new Vector3(50f, 0f, 0f), 3f), "height", 4f, scale), false), 5f, "a column");
            Near(Reach(Tool(Zone(FieldShape.Plane, new Vector3(50f, 0f, 0f), 4f), "lift", 1f, scale), false), Mathf.Sqrt(16f + 4f + 4f), "a plane");
        }
    }
}
