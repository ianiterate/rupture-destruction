using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What heat makes soft, and what it melts.</content>
public partial class Suite
{
    // A box that heat makes soft.
    static RuptureMeltable Melting(string name, Vector3 size, params (string name, Variant value)[] set)
    {
        var one = new RuptureMeltable { Name = name };
        foreach (var (setting, value) in set) one.Set(setting, value);
        one.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size }, MaterialOverride = grey });
        return one;
    }

    // Something that stands there, with a body of the game's own.
    void Still(Vector3 at, Vector3 size)
    {
        var body = Enter(new StaticBody3D(), at);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
    }

    // How high the first thing is that a ray meets, straight up or down.
    float? HeightMet(Vector3 from, float way)
    {
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + new Vector3(0f, way, 0f)));
        return hit.Count == 0 ? null : hit["position"].AsVector3().Y;
    }

    // A torch held to something for so long, worked out here and now.
    static void Burn(MeltableObject one, HotMesh hot, Vector3 torch, float seconds, float temperature = 2400f)
    {
        const float step = 0.02f;
        var frame = UnityEngine.Matrix4x4.TRS(one.transform.position, one.transform.rotation, UnityEngine.Vector3.one);
        for (int i = 0; i < seconds / step; i++)
        {
            hot.Take();
            if (temperature > 0f) hot.Warm(frame.inverse.MultiplyPoint3x4(UnityEngine.Vector3.From(torch)), 1.6f, temperature, step, one.Matter.Heat);
            hot.Step(one, one.gameObject.scene.GetPhysicsScene(), frame, 0f, step);
        }

        hot.Take();
        hot.Follow();
    }

    static (float solidAt, float weight, float lowest, float farthest, int sum) Look(HotMesh hot)
    {
        float x = 0f, solid = 0f, weight = 0f, lowest = float.MaxValue, farthest = 0f;
        var sum = default(HashCode);
        for (int i = 0; i < hot.Drops.Count; i++)
        {
            if (hot.Drops.State[i] == MeltJob.Gone) continue;
            var at = hot.Drops.At[i];
            weight += hot.Drops.Mass[i];
            lowest = Mathf.Min(lowest, at.y);
            farthest = Mathf.Max(farthest, new Vector2(at.x, at.z).Length());
            sum.Add(at);
            if (hot.Drops.State[i] == MeltJob.Solid) { x += at.x; solid++; }
        }

        return (x / Mathf.Max(1f, solid), weight, lowest, farthest, sum.ToHashCode());
    }

    /// <summary>What melts weighs what it weighed, runs from the side of the flame over the floor, and sets.</summary>
    [Test]
    public async Task WhatMeltsWeighsWhatItWeighed()
    {
        Ground();
        var one = Enter(Melting("Block", Vector3.One * 1.2f, ("drops", 1200)), Vector3.Up * 0.6f);
        await Steps(2);
        var torch = new Vector3(0.9f, 0.7f, 0f);
        Check(HotMesh.TryMake(one.Live, out var hot), "its mesh can melt");
        using (hot)
        {
            one.Live.Hold(hot.Lattice, one.Live.gameObject.scene.GetPhysicsScene());
            Burn(one.Live, hot, torch, 3.1f);
            float whole = Look(hot).weight;
            Near(whole * Mathf.Pow(hot.Drops.Grid.Spacing, 3f), 1.728f, "the drops together are as large as the block");
            Burn(one.Live, hot, torch, 5f);
            var now = Look(hot);
            Check(hot.Melted is > 0.12f and < 0.75f, $"some of it has melted: {hot.Melted}");
            Check(Mathf.Abs(now.weight - whole) < whole * 0.001f, "and weighs what it weighed");
            Check(now.solidAt < -0.05f, $"it is eaten from the side of the torch: {now.solidAt}");
            Check(now.lowest > -0.01f, $"it runs over the floor, not through it: {now.lowest}");
            Check(now.farthest is > 1f and < 4f, $"out from under the block: {now.farthest}");
            float reach = 0f;
            foreach (var p in hot.Mesh.vertices) if (Mathf.Abs(p.y) < 0.2f && Mathf.Abs(p.z) < 0.2f) reach = Mathf.Max(reach, p.x);
            Check(reach < 0.5f, $"the skin has drawn back before the torch: {reach}");
            Burn(one.Live, hot, torch, 25f, 0f);
            Check(!hot.Runs, "without the torch it sets");
            hot.SetBack();
            Check(Mathf.IsZeroApprox(hot.Melted) && !hot.TryGetPoolBounds(out _), "put back, it is whole again");
            Near(hot.Mesh.bounds.size.x, 1.2f, "and as wide as it was");
        }
    }

    /// <summary>The same heat melts it the same way, to the last bit, also once it was put back.</summary>
    [Test]
    public async Task TheSameHeatMeltsItTheSameWay()
    {
        Ground();
        var one = Enter(Melting("Block", Vector3.One * 1.2f, ("drops", 1200)), Vector3.Up * 0.6f);
        await Steps(2);
        var sums = new HashSet<int>();
        for (int round = 0; round < 2; round++)
        {
            Check(HotMesh.TryMake(one.Live, out var hot), "its mesh can melt");
            using (hot)
            {
                one.Live.Hold(hot.Lattice, one.Live.gameObject.scene.GetPhysicsScene());
                for (int again = 0; again < 2; again++)
                {
                    Burn(one.Live, hot, new Vector3(0.7f, 0.3f, 0.4f), 7f);
                    Check(hot.Melted > 0.03f, "it melts");
                    sums.Add(Look(hot).sum);
                    hot.SetBack();
                }
            }
        }

        Check(sums.Count == 1, $"four times the same: {sums.Count} different");
    }

    /// <summary>A beam sags where it is hot, is struck where it is then, keeps the shape it has when it cools, and is straight again put back.</summary>
    [Test]
    public async Task AHotBeamSagsAndKeepsItsShape()
    {
        Ground();
        foreach (float x in new[] { -2.4f, 2.4f, 17.6f, 22.4f }) Still(new Vector3(x, 1f, 0f), new Vector3(0.4f, 2f, 0.4f));
        var beam = Enter(Melting("Hot", new Vector3(5f, 0.2f, 0.3f)), Vector3.Up * 2.1f);
        var cold = Enter(Melting("Cold", new Vector3(5f, 0.2f, 0.3f)), new Vector3(20f, 2.1f, 0f));
        var ball = Enter(Melting("Block", Vector3.One, ("detail", 8)), new Vector3(0f, 0.5f, 12f));
        int softened = 0;
        beam.Softened += () => softened++;
        var fire = new RuptureFlame { Position = Vector3.Up * 2f };
        fire.Set("temperature", 1200f); fire.Set("radius", 5f);
        AddChild(fire);
        var furnace = new RuptureFlame { Position = new Vector3(0f, 0.5f, 12f) };
        furnace.Set("temperature", 2500f); furnace.Set("radius", 3f);
        AddChild(furnace);
        await Steps(500);
        Check(beam.IsBent && softened == 1, $"it is bent, and said so once: {softened}");
        Check(beam.Hottest > 600f && beam.Strength < 0.9f, $"it is hot and weak: {beam.Hottest}, {beam.Strength}");
        var box = beam.Live.WorldBounds;
        Check(box.min.y < 1.85f, $"it sags: {box.min.y}");
        Check(box.max.y > 2.15f, $"from where it lies on its posts: {box.max.y}");
        Check(HeightMet(new Vector3(0f, 0.5f, 0f), 5f) is { } under && Mathf.Abs(under - box.min.y) < 0.06f, $"and is struck where it is now: {HeightMet(new Vector3(0f, 0.5f, 0f), 5f)}");
        Check(!cold.IsBent && Mathf.IsEqualApprox(cold.Hottest, 20f), "the cold one is straight");
        var pool = ball.Live.WorldBounds;
        Check(ball.Melted > 0.5f && pool.size.y < 0.75f && pool.size.x > 1.05f && pool.min.y > -0.05f, $"the block runs out over the floor: {ball.Melted}, {pool}");
        fire.Enabled = furnace.Enabled = false;
        beam.Set("cool_time", 2f);
        ball.Set("cool_time", 2f);
        await Steps(700);
        float sagged = beam.Live.WorldBounds.min.y;
        await Steps(100);
        Check(Mathf.Abs(beam.Live.WorldBounds.min.y - sagged) < 1e-3f, "cooled, it keeps the shape it has");
        Check(RuptureLimits.RestoreAll() >= 2, "put back with everything else");
        await Steps(2);
        Near(beam.Live.WorldBounds.min.y, 2f, "it is straight");
        Near(HeightMet(new Vector3(0f, 0.5f, 0f), 5f) ?? 0f, 2f, "and struck there");
        Check(HeightMet(new Vector3(1.2f, 2f, 12f), -5f) is < 0.01f, "the pool is gone");
    }

    /// <summary>An object that melts too breaks in the shape it was bent to, and only what is still solid of it; what has set carries.</summary>
    [Test]
    public async Task HalfMoltenItBreaksAndWhatHasSetCarries()
    {
        Ground();
        var broken = new RuptureObject { Name = "Broken", Matter = RuptureMatter.Preset("steel") };
        broken.Set("pieces", 8); broken.Set("hold_together", false);
        broken.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = Vector3.One * 1.2f }, MaterialOverride = grey });
        var melts = new RuptureMeltable();
        melts.Set("drops", 800);
        broken.AddChild(melts);
        Enter(broken, Vector3.Up * 0.6f);
        var set = Enter(Melting("Set", Vector3.One * 1.2f, ("drops", 800)), new Vector3(8f, 0.6f, 0f));
        await UntilCut(broken);
        for (int i = 0; i < 700 && (melts.Melted < 0.3f || set.Melted < 0.3f); i++)
        {
            foreach (var one in new[] { melts, set }) if (one.Melted < 0.3f) RuptureFlame.At(one.GlobalPosition + new Vector3(0.9f, 0.2f, 0f), 1.6f, 2600f, 0.04f);
            await Steps(1);
        }

        Check(melts.Melted > 0.29f && set.Melted > 0.29f && melts.IsBent, $"a third of both has melted: {melts.Melted}, {set.Melted}");
        foreach (var one in new[] { melts, set }) one.Set("cool_time", 1f);
        float share = melts.Melted, left = 0f;
        broken.Break(broken.GlobalPosition);
        Check(broken.IsBroken, "it breaks");
        foreach (var piece in Loose(broken)) left += MeshSlicer.Volume(piece.GetComponent<UnityEngine.MeshFilter>().sharedMesh);
        Check(Mathf.Abs(left - 1.728f * (1f - share)) < 0.15f, $"only what was still solid: {left}");
        await Steps(600);
        Near(melts.Melted, share, "what had melted stays that");
        Check(set.Hottest < 40f, $"it is cold: {set.Hottest}");
        Check(HeightMet(new Vector3(8.95f, 2f, 0f), -5f) is > 0.02f and < 0.6f, $"one stands on what has set: {HeightMet(new Vector3(8.95f, 2f, 0f), -5f)}");
        broken.Restore();
        RuptureMeltable.RestoreAll();
        await Steps(2);
        Check(!broken.IsBroken && Mathf.IsZeroApprox(melts.Melted), "both are put back");
        Near(set.Live.WorldBounds.size.x, 1.2f, "and whole");
        Check(HeightMet(new Vector3(8.95f, 2f, 0f), -5f) is < 0.01f, "the pool is gone");
    }

    /// <summary>One that moves weighs what its size and matter make it, stands still while it is soft, and is a body again once it is cold.</summary>
    [Test]
    public async Task ALooseBarIsABodyAgainOnceItIsCold()
    {
        Ground();
        foreach (float x in new[] { -2.4f, 2.4f }) Still(new Vector3(x, 1f, 0f), new Vector3(0.4f, 2f, 0.4f));
        var bar = Melting("Bar", new Vector3(5f, 0.2f, 0.3f));
        bar.Moves = true;
        Enter(bar, Vector3.Up * 2.1f);
        await Steps(30);
        var body = bar.Live.GetComponent<UnityEngine.Rigidbody>();
        Check(Mathf.Abs(body.mass - 0.3f * 7850f) < 1f, $"steel, if nothing is said: {body.mass}");
        for (int i = 0; i < 600 && !(bar.IsBent && body.isKinematic); i++) { bar.Heat(bar.GlobalPosition, 3f, 1100f, 0.02f); await Steps(1); }
        Check(bar.IsBent && body.isKinematic, "soft, it is not a body's to move");
        bar.Set("cool_time", 1f);
        await Steps(400);
        Check(bar.IsBent && !body.isKinematic, "cold, it is a body again");
        body.AddForce(UnityEngine.Vector3.up * 5f, UnityEngine.ForceMode.VelocityChange);
        await Steps(15);
        Check(bar.GlobalPosition.Y > 2.4f, $"that can be thrown, and its node goes along: {bar.GlobalPosition}");
        var made = bar.Live.gameObject;
        bar.Free();
        await Steps(2);
        Check(!made, "it goes with its node");
    }
}
