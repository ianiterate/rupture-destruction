using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>How a striker as small as a bullet flies: 8 m in one physics step.</content>
public partial class Suite
{
    // Fires a bullet along -Z from z = 0, at a height.
    RigidBody3D Bullet(float high)
    {
        var bullet = new RigidBody3D { Mass = 0.02f, GravityScale = 0f, LinearDamp = 0f, LinearDampMode = RigidBody3D.DampMode.Replace, Position = new Vector3(0f, high, 0f), LinearVelocity = new Vector3(0f, 0f, -400f) };
        bullet.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.006f } });
        bullet.AddChild(new RuptureStriker());
        AddChild(bullet);
        return bullet;
    }

    static StaticBody3D Block(string name, Vector3 at)
    {
        var block = Own<StaticBody3D>(name, at);
        block.Scale = Vector3.One * 0.5f;
        return block;
    }

    /// <summary>A block stops a bullet, and what stands behind that is not struck.</summary>
    [Test]
    public async Task ABulletStrikesTheFirstThingOnItsWay()
    {
        Ground();
        AddChild(Block("Steel", new Vector3(0f, 1f, -4f)));
        var behind = Enter(Column(), new Vector3(0f, 0f, -6f));
        await UntilCut(behind);
        var bullet = Bullet(1f);
        await Steps(6);
        Check(!behind.IsBroken, "what stands behind the block is not struck");
        Check(bullet.Position.Z > -3.6f, $"the block stopped it: {bullet.Position.Z}");
    }

    /// <summary>A bullet goes on straight past what it does not hit.</summary>
    [Test]
    public async Task ABulletFliesPastWhatItDoesNotHit()
    {
        AddChild(Block("Left", new Vector3(-0.53f, 5f, -5f)));
        AddChild(Block("Right", new Vector3(0.53f, 5f, -7f)));
        AddChild(Block("Above", new Vector3(0f, 5.53f, -9f)));
        await Steps(3);
        var bullet = Bullet(5f);
        await Steps(6);
        Check(bullet.Position.Z < -30f, $"none of them stopped it: {bullet.Position.Z}");
        Check(new Vector2(bullet.Position.X, bullet.Position.Y - 5f).Length() < 0.01f, $"nor turned it off its way: {bullet.Position}");
        Check(Mathf.Abs(bullet.LinearVelocity.Length() - 400f) < 0.5f, $"nor slowed it: {bullet.LinearVelocity.Length()}");
    }

    /// <summary>What a bullet strikes gets its momentum.</summary>
    [Test]
    public async Task ABulletHandsItsMomentumOver()
    {
        var block = Own<RigidBody3D>("Block", new Vector3(0f, 5f, -10f));
        block.GravityScale = 0f; block.Mass = 1.98f;
        AddChild(block);
        await Steps(3);
        Bullet(5f);
        await Steps(6);
        // 0.02 kg at 400 m/s: 8 kg m/s, shared by 2 kg.
        Check(Mathf.Abs(block.LinearVelocity.Z + 4f) < 0.3f, $"it goes at {-block.LinearVelocity.Z} m/s, not 4");
    }

    /// <summary>A heavy ball that flies past a column breaks nothing of it and is not turned off its way, whether it is a striker or a body of the game's own.</summary>
    [Test]
    public async Task WhatFliesPastBreaksNothing()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        await UntilCut(column);
        foreach (bool strikes in new[] { true, false })
        {
            var ball = Ball(new Vector3(1.4f, 1.5f, 20f), new Vector3(0f, 0f, -120f), 60f, strikes);
            ball.GravityScale = 0f; ball.LinearDampMode = RigidBody3D.DampMode.Replace; ball.ContinuousCd = true;
            await Steps(18);
            Check(ball.Position.Z < -15f, $"it is past the column: {ball.Position}");
            Check(!column.IsBroken, "which stands");
            Check(Mathf.Abs(ball.Position.X - 1.4f) < 0.01f, $"nor was it pushed aside: {ball.Position}");
            ball.QueueFree();
        }
    }

    /// <summary>A shot at a window takes glass and nothing of the wall round it, a cannon's round breaks the wall it hits, and a spent one nothing.</summary>
    [Test]
    public async Task ARoundBreaksOnlyWhatItHits()
    {
        Ground();
        var live = Stand(Window(20)).Live;
        await Steps(3);
        int Gone(string name)
        {
            var (first, end) = live.structure.PiecesOf(System.Array.FindIndex(live.structure.elements, e => e.name == name));
            int gone = 0;
            for (int g = first; g < end; g++) if (live.pieces.state[g] != Baked.PieceState.Standing) gone++;
            return gone;
        }

        // 10 cm from the wall beside the window.
        await Round(new Vector3(0.9f, 1.5f, 4f), 420f);
        Check(Gone("Pane") > 0, "the pane is shot through");
        Check(Gone("Sill") + Gone("Left") + Gone("Right") + Gone("Lintel") == 0, "and nothing else goes with it");
        await Round(new Vector3(-1.25f, 1.5f, 4f), 20f);
        Check(Gone("Left") == 0, "a spent round breaks nothing");
        await Round(new Vector3(-1.25f, 1.5f, 4f), 420f);
        Check(Gone("Left") > 0, "a fast one breaks what it hits");
    }

    /// <summary>One shot leaves one mark, however the round slides and bounces on.</summary>
    [Test]
    public async Task ARoundLeavesOneMark()
    {
        Ground();
        var wall = new RuptureBuilding { Name = "Wall" };
        for (int i = 0; i < 4; i++) Part(wall, $"Panel{i}", new Vector3(i * 2f, 1.5f, 0f), new Vector3(2f, 3f, 0.3f), "steel");
        Stand(wall);
        await Steps(3);
        int had = RuptureBulletMarks.Count;
        await Round(new Vector3(-3.5f, 1.5f, 4f), 420f, new Vector3(1f, 0f, -1f).Normalized());
        Check(RuptureBulletMarks.Count == had + 1, $"one, not {RuptureBulletMarks.Count - had}");
    }

    // Fires a cannon's round, and takes it away after a second.
    async Task Round(Vector3 from, float speed, Vector3? way = null)
    {
        var round = new RigidBody3D { Mass = 0.6f, GravityScale = 0f, Position = from, LinearVelocity = (way ?? Vector3.Forward) * speed };
        round.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.0175f } });
        round.AddChild(new RuptureStriker());
        AddChild(round);
        await Steps(50);
        round.Free();
    }
}
