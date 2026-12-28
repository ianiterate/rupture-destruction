using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>The same blows, the same collapse, round after round.</content>
public partial class Suite
{
    // Where all is that moves and is not held, to the last bit.
    static uint Checksum(IEnumerable<Node3D> more, out int count)
    {
        var bodies = new List<Baked.BakedBody>(UnityEngine.Object.FindObjectsByType<Baked.BakedBody>());
        bodies.Sort((a, b) => a.id.CompareTo(b.id));
        count = bodies.Count;
        uint sum = 2166136261;
        void Take(float f) => sum = (sum ^ (uint)BitConverter.SingleToInt32Bits(f)) * 16777619;
        void TakeAll(Vector3 at, Quaternion turn) { foreach (float f in new[] { at.X, at.Y, at.Z, turn.X, turn.Y, turn.Z, turn.W }) Take(f); }
        foreach (var body in bodies) TakeAll(body.rb.position.G, body.rb.rotation.G);
        foreach (var node in more) TakeAll(node.Position, node.Quaternion);
        return sum;
    }

    /// <summary>With a RuptureRepeat in the level, a building that was put back and is struck the same way comes down the same way, to the last bit.</summary>
    [Test]
    public async Task EveryRoundIsTheSameWhateverWasPlayedInBetween()
    {
        // (The floor is a CSG shape: those do not move into another world by themselves.)
        AddChild(new CsgBox3D { Size = new Vector3(200f, 1f, 200f), Position = new Vector3(0f, -0.5f, 0f), UseCollision = true });
        var frame = Frame(4);
        frame.Set("strain", true);
        frame.Set("safety", 1.5f);
        Stand(frame);
        // A ball on a chain hangs beside it, and one is thrown.
        var hook = new StaticBody3D { Position = new Vector3(8f, 12f, 0f) };
        AddChild(hook);
        var hanging = Ball(new Vector3(13f, 7f, 0f), Vector3.Zero, 2000f);
        var chain = new PinJoint3D { Position = hook.Position };
        AddChild(chain);
        chain.NodeA = chain.GetPathTo(hook);
        chain.NodeB = chain.GetPathTo(hanging);
        var ball = Ball(new Vector3(-15f, 4f, 0.3f), Vector3.Zero, 1500f);
        var eye = new RayCast3D { Position = new Vector3(0f, 40f, 0f), TargetPosition = new Vector3(0f, -50f, 0f) };
        AddChild(eye);
        var way = new NavigationAgent3D();
        ball.AddChild(way);
        var repeat = new RuptureRepeat();
        int rounds = 0;
        repeat.RoundBegan += () => rounds++;
        AddChild(repeat);
        var old = GetWorld3D();
        var sums = new List<uint>();
        await Steps(3);
        Check(rounds == 1 && GetWorld3D() != old, "the level is in a world of its own");
        eye.ForceRaycastUpdate();
        Check(eye.IsColliding() && eye.GetCollisionPoint().Y > 10f, "rays meet the building there");
        Check(way.GetNavigationMap() == GetWorld3D().NavigationMap, "and what finds its way does so there");
        for (int round = 0; round < 4; round++)
        {
            if (round == 2)
            {
                frame.Break(new Vector3(1f, 3f, 1f), 3f);
                await Steps(83);
            }

            RuptureBuilding.RestoreAll();
            Put(hanging, new Vector3(13f, 7f, 0f), Vector3.Zero);
            Put(ball, new Vector3(-15f, 4f, 0.3f), Vector3.Zero);
            await Steps(10);
            ball.LinearVelocity = new Vector3(28f, 1f, 0f);
            int bodies = 0;
            uint sum = 0;
            for (int i = 0; i < 5; i++)
            {
                await Steps(50);
                sum = sum * 31 + Checksum(new Node3D[] { ball, hanging }, out bodies);
            }

            GD.Print($"round {round + 1}: {bodies} parts, {frame.StandingShare:F3} stands, {sum:x8}");
            Check(bodies > 3 && frame.StandingShare < 0.95f, "something came loose");
            Check(hanging.Position.DistanceTo(hook.Position) < 7.3f, "the chain holds");
            sums.Add(sum);
        }

        Check(sums.TrueForAll(s => s == sums[0]), "every round ends where the first did");
        repeat.Free();
        await Steps(3);
        Check(frame.StandingShare < 1f, "without it the level goes on");
    }

    static void Put(RigidBody3D body, Vector3 at, Vector3 speed)
    {
        body.Transform = new Transform3D(Basis.Identity, at);
        body.LinearVelocity = speed;
        body.AngularVelocity = Vector3.Zero;
        body.Sleeping = false;
        body.ResetPhysicsInterpolation();
    }
}
