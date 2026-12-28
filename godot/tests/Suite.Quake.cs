using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Earthquakes.</content>
public partial class Suite
{
    static RuptureZone Quake(float shake, float rate, params (string name, Variant value)[] settings) =>
        Zone(FieldShape.Ball, Vector3.Zero, 80f, new (string, Variant)[] { ("outward", 0f), ("shake", shake), ("shake_rate", rate), ("lasts", 8f) }.Concat(settings).ToArray());

    RuptureBuilding StandStrained(int floors, Vector3 at, bool strain = true)
    {
        var frame = Frame(floors);
        frame.Set("strain", strain);
        frame.Set("uneven", 0f);
        frame.Position = at;
        return Stand(frame);
    }

    // In which step each of them first lost something, -1 if it did not.
    async Task<int[]> Falls(int steps, params RuptureBuilding[] all)
    {
        int[] first = all.Select(_ => -1).ToArray();
        for (int i = 0; i < steps; i++)
        {
            await Steps(1);
            for (int b = 0; b < all.Length; b++) if (first[b] < 0 && all[b].StandingShare < 0.999f) first[b] = i;
        }

        return first;
    }

    /// <summary>A light one strains a building and leaves it as it was, a strong one brings it down.</summary>
    [Test]
    public async Task AnEarthquakeBringsDownWhatCannotStandIt()
    {
        Ground();
        var frame = StandStrained(2, Vector3.Zero);
        var column = new UnityEngine.Vector3(2f, 1.5f, 2f);
        await UntilWeighed(frame, column);
        float before = frame.Live.StrainAt(column), most = 0f;
        AddChild(Quake(0.1f, 3.5f));
        for (int i = 0; i < 500; i++) { await Steps(1); most = Mathf.Max(most, frame.Live.StrainAt(column)); }
        Check(frame.StandingShare > 0.9999f, "it stands");
        Check(most > before * 1.5f && most < 1f, $"but it was strained: {before}, then {most}");
        Check(Mathf.Abs(frame.Live.StrainAt(column) - before) < before * 0.05f, $"and is no more: {frame.Live.StrainAt(column)}");
        AddChild(Quake(0.45f, 3.5f));
        await Steps(600);
        Check(frame.StandingShare < 0.2f, $"down: {frame.StandingShare}");
    }

    /// <summary>Slow shaking brings down a tall building and leaves a low one, quick shaking the other way round.</summary>
    [Test]
    public async Task ABuildingAnswersAtItsOwnRate()
    {
        Ground();
        foreach (var (rate, shake, tall) in new[] { (1.3f, 0.2f, true), (4.5f, 0.35f, false) })
        {
            var low = StandStrained(2, new Vector3(-25f, 0f, 0f));
            var high = StandStrained(12, new Vector3(25f, 0f, 0f));
            await Steps(20);
            AddChild(Quake(shake, rate));
            int[] first = await Falls(420, low, high);
            Check(first[tall ? 1 : 0] >= 0 && first[tall ? 0 : 1] < 0, $"at {rate} a second: the low one in step {first[0]}, the tall one in step {first[1]}");
            low.QueueFree(); high.QueueFree();
            await Steps(5);
        }
    }

    /// <summary>It is the same every time: the same parts go in the same steps.</summary>
    [Test]
    public async Task TheSameEarthquakeBringsTheSameDown()
    {
        Ground();
        var frame = StandStrained(4, Vector3.Zero);
        AddChild(new RuptureRepeat());
        var quake = Quake(0.3f, 2f, ("from_start", false));
        AddChild(quake);
        await Steps(3);
        var rounds = new List<string>();
        for (int round = 0; round < 2; round++)
        {
            RuptureBuilding.RestoreAll();
            await Steps(10);
            quake.Fire();
            var went = new StringBuilder();
            for (int i = 0; i < 250; i++)
            {
                await Steps(1);
                went.Append(CultureInfo.InvariantCulture, $"{frame.Live.pieces.StandingCount} {Checksum([], out int bodies)} {bodies}, ");
            }

            rounds.Add(went.ToString());
        }

        Check(frame.StandingShare < 0.5f, $"it comes down: {frame.StandingShare}");
        Check(rounds[0] == rounds[1], "twice the same");
    }

    /// <summary>As a wave it reaches one building after the other.</summary>
    [Test]
    public async Task AnEarthquakeTravels()
    {
        Ground();
        var near = StandStrained(4, new Vector3(10f, 0f, 0f));
        var far = StandStrained(4, new Vector3(60f, 0f, 0f));
        await Steps(20);
        AddChild(Quake(0.45f, 2f, ("wave_speed", 40f), ("wave_length", 0f)));
        int[] first = await Falls(400, near, far);
        Check(first[0] >= 0 && Mathf.Abs(first[1] - first[0] - 50f / 40f * 50f) < 3f, $"the far one 1.25 s later: steps {first[0]} and {first[1]}");
    }

    /// <summary>What is loose slides when it is shaken harder than it holds on to the ground. A game can ask how the ground goes.</summary>
    [Test]
    public async Task LooseThingsSlideInAnEarthquake()
    {
        Ground();
        async Task<float> Slid(float shake)
        {
            var box = new RigidBody3D { Mass = 100f, Position = new Vector3(0f, 0.5f, 0f), PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.5f } };
            box.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One } });
            AddChild(box);
            await Steps(50);
            var quake = Quake(shake, 1.5f);
            AddChild(quake);
            float far = 0f, most = 0f;
            for (int i = 0; i < 380; i++)
            {
                await Steps(1);
                far = Mathf.Max(far, new Vector2(box.Position.X, box.Position.Z).Length());
                most = Mathf.Max(most, RuptureZone.ShakingAt(Vector3.Zero).Length());
            }

            Check(most > shake * 9.8f * 0.85f && most <= shake * 9.81f, $"as hard as it was told: {most} m/s2 for {shake}");
            await Steps(60);
            Check(RuptureZone.ShakingAt(Vector3.Zero) == Vector3.Zero, "and then still");
            box.Free(); quake.Free();
            return far;
        }

        float light = await Slid(0.3f), hard = await Slid(0.9f);
        Check(light < 0.02f && hard > 0.05f, $"{light} m and {hard} m");
    }

    /// <summary>Without its loads being followed only what tips over goes: a frame as wide as it is tall stands.</summary>
    [Test]
    public async Task WithoutStrainOnlyWhatTipsOverFalls()
    {
        Ground();
        var low = StandStrained(1, new Vector3(-25f, 0f, 0f), strain: false);
        var high = StandStrained(12, new Vector3(25f, 0f, 0f), strain: false);
        await Steps(20);
        AddChild(Quake(0.6f, 1.3f));
        int[] first = await Falls(450, low, high);
        Check(first[0] < 0 && first[1] >= 0, $"the low one in step {first[0]}, the tall one in step {first[1]}");
    }
}
