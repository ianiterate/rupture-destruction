using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What strikes, burns, blows and plays back.</content>
public partial class Suite
{
    /// <summary>A ball breaks a wall, goes on, and is slower for it.</summary>
    [Test]
    public async Task BallBreaksWallAndSlowsDown()
    {
        Ground();
        var wall = new RuptureBuilding { Name = "Wall" };
        Part(wall, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(5f, 3f, 0.25f), "brick");
        Stand(wall);
        var ball = Ball(new Vector3(0f, 1.6f, 5f), new Vector3(0f, 1f, -20f));
        await Steps(40);
        Check(wall.StandingShare < 0.97f, $"it has a hole: {wall.StandingShare}");
        Check(ball.Position.Z < -1f, $"the ball went through: {ball.Position.Z}");
        Check(ball.LinearVelocity.Z > -19.5f, $"and lost speed: {ball.LinearVelocity.Z}");
    }

    /// <summary>A body of the game's own, without a striker, lies on a slab.</summary>
    [Test]
    public async Task OwnBodyRestsOnTheBuilding()
    {
        Ground();
        var frame = Stand(Frame(1));
        var box = Ball(new Vector3(0f, 5f, 0f), Vector3.Zero, 50f, false);
        await Steps(150);
        Check(Mathf.Abs(box.Position.Y - 3.8f) < 0.05f, $"it lies on the slab: {box.Position.Y}");
        Check(frame.StandingShare > 0.9999f, "which does not break");
    }

    /// <summary>A charge breaks what is near and says how much.</summary>
    [Test]
    public async Task ChargeBreaksWhatIsNear()
    {
        Ground();
        var frame = Stand(Frame());
        var charge = new RuptureCharge { Position = new Vector3(2f, 1f, 2.6f) };
        charge.Set("energy", 6e6f);
        float freed = -1f;
        charge.Exploded += f => freed = f;
        AddChild(charge);
        await Steps(5);
        charge.Explode();
        await Steps(5);
        Check(freed > 50f, $"it says what it broke loose: {freed}");
        Check(frame.StandingShare < 1f, "and something did");
    }

    /// <summary>A blast throws the game's own bodies too, also one that lay so still that the physics had put it to sleep. It goes off where it was just put.</summary>
    [Test]
    public async Task ChargeThrowsWhatLiesLoose()
    {
        Ground();
        var drum = new RigidBody3D { Mass = 24f, Position = new Vector3(2f, 0.5f, 0f) };
        drum.AddChild(new CollisionShape3D { Shape = new BoxShape3D() });
        drum.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh() });
        drum.AddChild(new RuptureDentable());
        AddChild(drum);
        var charge = new RuptureCharge { Position = new Vector3(60f, 1f, 0f) };
        AddChild(charge);
        await Until(() => drum.Sleeping, "it lies still");
        charge.Position = Vector3.Up;
        charge.Explode();
        await Steps(25);
        Check(drum.Position.X > 3f, $"it is thrown away from the blast: {drum.Position.X:F2} m");
    }

    /// <summary>What is moved through a scene breaks what comes within its reach, and nothing else.</summary>
    [Test]
    public async Task TouchBreaksWhatItReaches()
    {
        Ground();
        var column = Enter(Column(), new Vector3(20f, 0f, 0f));
        var frame = Stand(Frame());
        var touch = new RuptureTouch { Position = new Vector3(24f, 1.5f, 0f) };
        touch.Set("radius", 1f);
        touch.Set("energy", 1e7f);
        touch.Set("every", 0.05f);
        AddChild(touch);
        await Steps(20);
        Check(!column.IsBroken && Mathf.IsZeroApprox(touch.Freed), "out of reach");
        touch.Position = new Vector3(21f, 1.5f, 0f);
        await Until(() => column.IsBroken, "moved into reach");
        await Steps(5);
        Check(touch.Freed > 100f, $"it says what it freed: {touch.Freed}");
        touch.Enabled = false;
        touch.Position = new Vector3(-2f, 1.5f, -2f);
        await Steps(10);
        Check(frame.StandingShare > 0.9999f, "switched off it does nothing");
        Check(touch.Work() > 10f && frame.StandingShare < 1f, "unless it is told to");
    }

    /// <summary>Glass sounds as glass: what a matter has for sounds comes before those that hold for everything.</summary>
    [Test]
    public async Task WhatBreaksIsHeardByWhatItIsMadeOf()
    {
        static AudioStreamWav Sound() => new() { Data = new byte[44100], MixRate = 44100, Format = AudioStreamWav.FormatEnum.Format16Bits };
        AudioStreamWav crack = Sound(), tinkle = Sound();
        var sounds = new RuptureSounds { Breaking = new() { crack } };
        sounds.Set("gap", 0f);
        AddChild(sounds);
        static bool Heard(AudioStream sound) => RuptureLoop.Instance.FindChildren("*", nameof(AudioStreamPlayer3D), true, false).Any(one => ((AudioStreamPlayer3D)one).Stream == sound);
        var plain = Enter(Column(), Vector3.Zero);
        var own = Column();
        own.Matter = (RuptureMatter)own.Matter.Duplicate();
        own.Matter.Sounds = new() { tinkle };
        Enter(own, new Vector3(7f, 0f, 0f));
        await UntilCut(plain);
        await UntilCut(own);
        plain.Break(new Vector3(0f, 1.5f, 0f));
        Check(Heard(crack) && !Heard(tinkle), "without any of its own: those of the node");
        await Steps(10);
        own.Break(new Vector3(7f, 1.5f, 0f));
        Check(Heard(tinkle), "its own come first");
    }

    /// <summary>What breaks is heard where it broke, on the bus that was picked, and no more often than asked.</summary>
    [Test]
    public async Task BreaksAreHeardWhereTheyAre()
    {
        AudioServer.AddBus();
        AudioServer.SetBusName(AudioServer.BusCount - 1, "Effects");
        var crack = new AudioStreamWav { Data = new byte[44100], MixRate = 44100, Format = AudioStreamWav.FormatEnum.Format16Bits };
        var sounds = new RuptureSounds { Bus = "Effects", Breaking = new() { crack }, Blasting = new() { crack } };
        sounds.Set("gap", 60f);
        AddChild(sounds);
        var one = Enter(Column(), new Vector3(7f, 0f, 0f));
        var two = Enter(Column(), new Vector3(-7f, 0f, 0f));
        await UntilCut(one);
        await UntilCut(two);
        one.Break(new Vector3(7f, 1.5f, 0f));
        two.Break(new Vector3(-7f, 1.5f, 0f));
        Check(sounds.Played == 1, $"the second comes too soon after the first: {sounds.Played}");
        var players = RuptureLoop.Instance.FindChildren("*", nameof(AudioStreamPlayer3D), true, false);
        Check(players.Count == 1 && players[0] is AudioStreamPlayer3D { Playing: true } player && player.Position.DistanceTo(new Vector3(7f, 1.5f, 0f)) < 1.5f && player.Bus == "Effects", "it plays where the first one broke");
        RuptureBuilding.Blast(new Vector3(0f, 1f, 0f), 1e6f);
        Check(sounds.Played == 2, "a blast is another kind of sound");
        sounds.Free();
        await Steps(2);
        Check(RuptureLoop.Instance.FindChildren("*", nameof(AudioStreamPlayer3D), true, false).Count == 0, "and with it they are gone");
        AudioServer.RemoveBus(AudioServer.BusCount - 1);
    }

    /// <summary>A charge that is to go off at the start does, and a recorder that is to record from the start does too.</summary>
    [Test]
    public async Task WhatIsToBeginAtTheStartDoes()
    {
        Ground();
        var frame = Stand(Frame());
        var charge = new RuptureCharge { Position = new Vector3(2f, 1f, 2.6f) };
        var replay = new RuptureReplay();
        var later = new RuptureReplay();
        charge.Set("explode_at_start", true);
        replay.Set("record_at_start", true);
        int went = 0;
        charge.Exploded += _ => went++;
        foreach (var one in new Node[] { charge, replay, later }) AddChild(one);
        await Steps(10);
        Check(went == 1, $"it goes off once: {went}");
        Check(frame.StandingShare < 0.99f, $"and breaks something: {frame.StandingShare}");
        Check(replay.IsRecording, "it records by itself");
        Check(!later.IsRecording, "one that was not asked to does not");
    }

    /// <summary>The editor draws each tool as large as what it reaches, also when its node was made larger.</summary>
    [Test]
    public void OutlinesShowWhatToolsReach()
    {
        foreach (float scale in new[] { 1f, 2f })
        {
            var charge = Tool(new RuptureCharge(), "radius", 3f, scale);
            Near(Reach(charge, false), 3f, "a charge breaks as far as its radius");
            Near(Reach(charge, true), 4.5f, "and throws half as far again");
            var flame = Tool(new RuptureFlame(), "range", 8f, scale);
            Near(Reach(flame, false), 8f + flame.Get("radius").AsSingle() * 0.5f, "a beam ends in the middle of its heat");
            var twister = Tool(new RuptureTwister(), "height", 20f, scale);
            Near(Reach(twister, false), new Vector2(twister.Get("radius").AsSingle(), 20f).Length(), "a twister is a column");
            var wind = Tool(new RuptureWindBox(), "size", new Vector3(2f, 4f, 6f), scale);
            Near(Reach(wind, false), new Vector3(1f, 2f, 3f).Length() * scale, "a wind's box grows with its node");
        }
    }

    T Tool<T>(T tool, string setting, Variant value, float scale)
        where T : RuptureTool
    {
        tool.Set(setting, value);
        tool.Scale = Vector3.One * scale;
        AddChild(tool);
        return tool;
    }

    // How far from the node its outline goes, m.
    static float Reach(RuptureTool tool, bool faint)
    {
        float most = 0f;
        var lines = tool.Outline();
        foreach (var p in faint ? lines.faint : lines.strong) most = Mathf.Max(most, (tool.GlobalTransform * p).DistanceTo(tool.GlobalPosition));
        return most;
    }

    static void Near(float value, float wanted, string what) => Check(Mathf.Abs(value - wanted) < 0.02f, $"{what}: {value} for {wanted}");

    /// <summary>In a fire a steel column bows, and then carries nothing any more.</summary>
    [Test]
    public async Task SteelBowsInAFire()
    {
        Ground();
        var frame = Stand(Frame(1, "steel"));
        var flame = new RuptureFlame { Position = new Vector3(2f, 1.5f, 2f) };
        flame.Set("temperature", 1100f); flame.Set("radius", 3f); flame.Set("speed", 40f);
        AddChild(flame);
        bool bowed = false;
        for (int i = 0; i < 600 && frame.StandingShare > 0.9999f; i++)
        {
            await Steps(1);
            bowed |= frame.Live.bends.All.Values.Any(bent => bent.shape.Bows);
        }
        Check(flame.Heating, "it reaches the column");
        Check(bowed, "the column bows");
        Check(frame.StandingShare < 0.9999f, "and gives way");
    }

    /// <summary>Wind pushes what is loose along its forward axis, -Z; a twister lifts it.</summary>
    [Test]
    public async Task WindAndTwisterMoveWhatIsLoose()
    {
        var a = Ball(new Vector3(0f, 2f, 0f), Vector3.Zero, 10f, false);
        var wind = new RuptureWindBox { Position = new Vector3(0f, 2f, 0f) };
        wind.Set("gusts", 0f);
        AddChild(wind);
        var b = Ball(new Vector3(42f, 0.5f, 0f), Vector3.Zero, 10f, false);
        var twister = new RuptureTwister { Position = new Vector3(40f, 0f, 0f) };
        twister.Set("lift", 25f);
        AddChild(twister);
        await Steps(25);
        Check(a.LinearVelocity.Z < -1f && Mathf.Abs(a.LinearVelocity.X) < 0.5f, $"it blows along -Z: {a.LinearVelocity}");
        Check(b.Position.Y > 0.6f, $"it lifts: {b.Position}");
    }

    /// <summary>A collapse is recorded, plays backwards to the standing building, and is put back whole.</summary>
    [Test]
    public async Task ReplayRunsBackToTheStandingBuilding()
    {
        Ground();
        var replay = new RuptureReplay();
        AddChild(replay);
        var frame = Stand(Frame());
        await Steps(5);
        replay.Record();
        await Steps(10);
        CutColumns(frame);
        await Steps(100);
        replay.Stop();
        Check(Mathf.Abs(replay.Duration - 2.2f) < 0.2f, $"it lasts as long as it did: {replay.Duration}");
        Check(frame.StandingShare < 0.5f, "it came down");
        bool ended = false;
        replay.Finished += back => ended = back;
        replay.Rewind(4f);
        for (int i = 0; i < 200 && !ended; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(ended, "it says that it reached the start");
        Check(frame.StandingShare > 0.9999f, "all of it stands again");
    }

    /// <summary>A blast that is told to leaves alone what is not in its group.</summary>
    [Test]
    public async Task ChargeKeepsToItsGroup()
    {
        Ground();
        var (one, other) = (Enter(Column(), new Vector3(-1.5f, 0f, 0f)), Enter(Column(), new Vector3(1.5f, 0f, 0f)));
        one.AddToGroup("may_break");
        await Until(() => one.IsReady && other.IsReady, "they are cut");
        var charge = new RuptureCharge { Position = new Vector3(0f, 1.5f, 0f) };
        charge.Set("energy", 2e7f);
        charge.Set("tag", "may_break");
        AddChild(charge);
        await Steps(2);
        charge.Explode();
        await Steps(10);
        Check(one.IsBroken, "what is in the group breaks");
        Check(!other.IsBroken, "what is not is left alone");
    }

    /// <summary>What a touch frees is thrown the way the node is turned.</summary>
    [Test]
    public async Task TouchPushesForward()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        await UntilCut(column);
        var touch = new RuptureTouch { Position = new Vector3(0f, 2f, 0f) };
        touch.Set("radius", 1.5f);
        touch.Set("push", new Vector3(0f, 0f, -8f));
        AddChild(touch);
        await Steps(4);
        Check(column.IsBroken, "it broke");
        float along = 0f;
        foreach (var piece in column.Live.Pieces) along += piece.linearVelocity.z;
        Check(along < -1f, $"its pieces go along -Z: {along}");
        Check(touch.Get("push").AsVector3().Z < 0f, "and the setting reads as it was set");
    }

    /// <summary>A watcher hears of every break and blast, and of none once it has left.</summary>
    [Test]
    public async Task WatcherHearsOfAll()
    {
        var watcher = new RuptureWatcher();
        int broke = 0, blew = 0;
        string of = "";
        float volume = 0f, reach = 0f;
        watcher.Fractured += (_, _, matter, much) => { broke++; of = matter; volume += much; };
        watcher.Exploded += (_, _, radius) => { blew++; reach = radius; };
        AddChild(watcher);
        var column = Enter(Column(), Vector3.Zero);
        await UntilCut(column);
        column.Break(new Vector3(0f, 1.5f, 0f));
        RuptureBuilding.Blast(new Vector3(30f, 1f, 0f), 2e6f);
        Check(broke > 0 && of.Length > 0 && volume > 0f, $"it heard the column: {broke} times, of {of}, {volume} m3");
        Check(blew == 1 && Mathf.Abs(reach - 1.6f) < 0.1f, $"and the blast, that reaches {reach} m");
        RemoveChild(watcher);
        RuptureBuilding.Blast(new Vector3(30f, 1f, 0f), 2e6f);
        Check(blew == 1, "out of the scene it hears nothing");
        watcher.Free();
    }
}
