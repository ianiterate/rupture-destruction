using System;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What the demo house showed, and the nodes round it: dust, settings in a scene.</content>
public partial class Suite
{
    const string BakedHouse = "res://demo/house_House_baked.res";

    RuptureBuilding House()
    {
        Ground();
        var made = new RuptureBuilding { Name = "House", Structure = ResourceLoader.Load<RuptureStructure>(BakedHouse) };
        made.Set("ragged_break", 0.8f); made.Set("landing_crack_reach", 4f); made.Set("crush_depth", 1.5f);
        AddChild(made);
        return made;
    }

    /// <summary>A heavy ball goes on through a window and its wall: what one touch broke is not paid for again by the next.</summary>
    [Test]
    public async Task HeavyBallGoesThroughAWindow()
    {
        var house = House();
        await Steps(5);
        var ball = Ball(new Vector3(-4f, 1.8f, 9f), new Vector3(0f, 0.5f, -22f), 6000f);
        await Steps(25);
        Check(house.StandingShare < 0.995f, "it broke something");
        Check(ball.Position.Z < 2f, $"it is inside: {ball.Position.Z}");
        Check(ball.LinearVelocity.Z < -8f, $"and goes on: {ball.LinearVelocity.Z}");
    }

    /// <summary>With its columns cut the house goes down storey by storey: no upright slice of it comes off.</summary>
    [Test]
    public async Task BlockOfStoreysIsNotSplitUpright()
    {
        var house = House();
        // (In a world of its own it falls the same way in every run. In another it may come to rest on enough stumps to carry it: 1 in 13 does.)
        AddChild(new RuptureRepeat());
        await Steps(5);
        house.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1.2f, 3f)), new Vector3(14f, 0.8f, 7f));
        float shortest = 99f, high = 0f;
        for (int i = 0; i < 120; i++)
        {
            await Steps(5);
            high = 0f;
            foreach (var body in house.Live.bodies.all)
            {
                if (!body.active || body.elements.Count < 20) continue;
                var size = house.Live.partShapes.BoxOf(body).size;
                high = Mathf.Max(high, size.y);
                if (size.y > 5f) shortest = Mathf.Min(shortest, Mathf.Max(size.x, size.z));
            }
        }
        Check(shortest > 9f, $"a slice of {shortest:F1} m of its 12 m came off");
        Check(high < 8f, $"it goes on down: {high:F1} m of its 12 are left in one part");
    }

    /// <summary>What breaks gives off dust, no more of it than asked for, and it is gone again after a while.</summary>
    [Test]
    public async Task BreaksGiveOffDust()
    {
        Ground();
        var dust = new RuptureDustCloud();
        dust.Set("most_in_the_air", 50);
        AddChild(dust);
        var frame = Stand(Frame());
        await Steps(5);
        CutColumns(frame);
        int most = 0;
        for (int i = 0; i < 60; i++) { await Steps(1); most = Math.Max(most, dust.InTheAir); }
        Check(most is > 20 and <= 50, $"there is dust, within its limit: {most}");
        RuptureLimits.RestoreAll();
        await Steps(1);
        Check(dust.InTheAir == 0, $"it is gone as all is put back: {dust.InTheAir}");
        CutColumns(frame);
        await Steps(500);
        Check(dust.InTheAir == 0 && frame.StandingShare < 1f, $"it has settled: {dust.InTheAir}");
    }

    /// <summary>A scene keeps the settings that were changed, and only those.</summary>
    [Test]
    public static void SceneKeepsOnlyWhatWasChanged()
    {
        var made = new RuptureBuilding { Name = "Kept" };
        made.Set("ragged_break", 0.4f);
        var scene = new PackedScene();
        Check(scene.Pack(made) == Error.Ok, "it is packed");
        var state = scene.GetState();
        var names = new string[state.GetNodePropertyCount(0)];
        for (int i = 0; i < names.Length; i++) names[i] = state.GetNodePropertyName(0, i);
        string kept = string.Join(" ", names);
        Check(kept == "script ragged_break", $"kept: {kept}");
        var back = scene.Instantiate<RuptureBuilding>();
        Check(Mathf.IsEqualApprox(back.Get("ragged_break").AsSingle(), 0.4f), "and it comes back");
        back.Free();
        made.Free();
    }

    /// <summary>The calls with fewer arguments do what the full ones do.</summary>
    [Test]
    public async Task ShortCallsWork()
    {
        Ground();
        var frame = Stand(Frame());
        await Steps(5);
        Check(frame.Break(new Vector3(2f, 1.5f, 2f), 0.6f) > 0f, "Break(point, radius) breaks something");
        frame.Restore();
        await Steps(5);
        frame.Collapse();
        await Steps(150);
        Check(frame.StandingShare < 0.5f, $"Collapse() brings it down: {frame.StandingShare}");
    }
}
