using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What fields do with buildings, their rubble and single objects.</content>
public partial class Suite
{
    /// <summary>The same damage breaks glass and brick and leaves concrete, timber and steel standing.</summary>
    [Test]
    public async Task AFieldBreaksWhatIsWeakerThanItsDamage()
    {
        Ground();
        string[] matters = { "glass", "brick", "concrete", "timber", "steel" };
        var row = new RuptureBuilding { Name = "Row" };
        for (int i = 0; i < matters.Length; i++) Part(row, matters[i], new Vector3(i * 4f, 1f, 0f), new Vector3(3f, 2f, 0.2f), matters[i]);
        Stand(row);
        await Steps(5);
        AddChild(Zone(FieldShape.Ball, new Vector3(8f, 1f, 0f), 30f, ("outward", 0f), ("damage", 50f), ("wave_speed", 60f), ("wave_length", 4f)));
        await Steps(60);
        var live = row.Live;
        foreach (string matter in matters)
        {
            var (first, end) = live.structure.PiecesOf(Element(live, name => name == matter));
            int stand = Enumerable.Range(first, end - first).Count(live.pieces.StandsYet);
            Check(matter is "glass" or "brick" ? stand == 0 : stand == end - first, $"{matter}: {stand} of {end - first} stand");
        }
    }

    // Until it is known what each part carries: that is worked out beside the game, so it takes as long as it takes.
    async Task UntilWeighed(RuptureBuilding building, UnityEngine.Vector3 part)
    {
        for (int i = 0; i < 2000 && building.Live.StrainAt(part) <= 0f; i++) await Steps(1);
        Check(building.Live.StrainAt(part) > 0f, "its loads are known");
    }

    /// <summary>Weakened, a building that follows its loads comes down by itself; put back it is as strong as it was. One that carries more does so as long as the field acts.</summary>
    [Test]
    public async Task AFieldWeakensAndLoads()
    {
        Ground();
        var frame = Stand(Strained());
        var column = new UnityEngine.Vector3(2f, 1.5f, 2f);
        await UntilWeighed(frame, column);
        float before = frame.Live.StrainAt(column);
        var heavy = Zone(FieldShape.Ball, new Vector3(0f, 3f, 0f), 20f, ("outward", 0f), ("load", 0.5f));
        AddChild(heavy);
        await Steps(30);
        Check(Mathf.Abs(frame.Live.StrainAt(column) - before * 1.5f) < before * 0.05f, $"half as much again: {before} and {frame.Live.StrainAt(column)}");
        heavy.QueueFree();
        await Steps(30);
        Check(Mathf.Abs(frame.Live.StrainAt(column) - before) < before * 0.05f, $"and then as before: {frame.Live.StrainAt(column)}");
        var weak = Zone(FieldShape.Ball, new Vector3(0f, 1.5f, 0f), 6f, ("outward", 0f), ("weaken", 0.95f));
        AddChild(weak);
        await Steps(300);
        Check(frame.StandingShare < 0.5f, $"it has come down: {frame.StandingShare}");
        weak.Stop();
        frame.Restore();
        await Steps(60);
        Check(frame.StandingShare > 0.9999f && Mathf.Abs(frame.Live.StrainAt(column) - before) < before * 0.05f, $"it stands again: {frame.StandingShare}, {frame.Live.StrainAt(column)}");
    }

    /// <summary>One that is smaller than a part works where it touches it: on a corner of a window, on one part of a wall, and on one part of a single object.</summary>
    [Test]
    public async Task ASmallFieldBreaksWhatItTouches()
    {
        Ground();
        var row = new RuptureBuilding { Name = "Row", GlassPieces = 24 };
        Part(row, "brick", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.3f), "brick");
        Part(row, "glass", new Vector3(6f, 1f, 0f), new Vector3(2f, 2f, 0.03f), "glass");
        Stand(row);
        var block = new RuptureObject { Name = "Block", Matter = RuptureMatter.Preset("concrete") };
        block.Set("pieces", 60);
        block.Set("hold_together", true);
        block.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(5f, 3f, 0.3f) }, MaterialOverride = grey });
        await UntilCut(Enter(block, new Vector3(0f, 1.5f, -6f)));
        await Steps(5);
        AddChild(Zone(FieldShape.Ball, new Vector3(0.7f, 1.2f, 0.1f), 0.15f, ("outward", 0f), ("damage", 100f), ("lasts", 0.1f)));
        AddChild(Zone(FieldShape.Ball, new Vector3(5.2f, 1.8f, 0f), 0.12f, ("outward", 0f), ("damage", 15f), ("lasts", 0.1f)));
        AddChild(Zone(FieldShape.Ball, new Vector3(1.6f, 2.1f, -6f), 0.35f, ("outward", 0f), ("damage", 600f), ("lasts", 0.1f)));
        await Steps(12);
        var live = row.Live;
        foreach (string part in new[] { "brick", "glass" })
        {
            var (first, end) = live.structure.PiecesOf(Element(live, name => name == part));
            int gone = Enumerable.Range(first, end - first).Count(g => !live.pieces.StandsYet(g));
            Check(gone > 0 && gone <= (end - first) / 3, $"{part}: {gone} of {end - first} pieces are gone");
        }

        Check(block.IsBroken && Loose(block).Count is > 0 and < 20, $"a part of the block: {Loose(block).Count} pieces of 60 are loose");
    }

    /// <summary>A wave breaks a wall and its windows into the room behind them, and not out towards itself.</summary>
    [Test]
    public async Task AWaveDrivesAWallIn()
    {
        Ground();
        var row = new RuptureBuilding { Name = "Row" };
        for (int i = 0; i < 4; i++) Part(row, $"brick{i}", new Vector3(i * 3.2f, 1.5f, 0f), new Vector3(3f, 3f, 0.25f), "brick");
        for (int i = 0; i < 2; i++) Part(row, $"glass{i}", new Vector3(i * 3.2f, 4f, 0f), new Vector3(3f, 2f, 0.03f), "glass");
        Stand(row);
        await Steps(5);
        AddChild(Zone(FieldShape.Ball, new Vector3(16f, 1.5f, -7f), 60f, ("falloff", (int)BlastFalloff.None), ("outward", 400f), ("damage", 90f), ("wave_speed", 200f), ("wave_length", 6f)));
        await Steps(40);
        var live = row.Live;
        Check(live.StandingPieces == 0, $"all of it is broken: {live.StandingPieces}");
        var lies = new System.Collections.Generic.List<(UnityEngine.Vector3 at, UnityEngine.Vector3 speed)>();
        RuptureDebris.Instance.Look(lies);
        var all = lies.Select(l => l.at.z).Concat(live.bodies.all.Where(b => b.active).Select(b => b.rb.worldCenterOfMass.z)).ToList();
        float into = all.Count(z => z > 0.6f) / (float)all.Count, outOf = all.Count(z => z < -0.6f) / (float)all.Count;
        Check(into > 0.6f && outOf < 0.05f, $"{into} of {all.Count} pieces went in, {outOf} out");
    }

    /// <summary>What a field damages and does not break is cracked: a look, and no more.</summary>
    [Test]
    public async Task WhatAFieldDamagesIsCracked()
    {
        Ground();
        var row = new RuptureBuilding { Name = "Row" };
        Part(row, "brick", new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 0.2f), "brick");
        Part(row, "steel", new Vector3(4f, 1f, 0f), new Vector3(3f, 2f, 0.2f), "steel");
        Stand(row);
        await Steps(5);
        AddChild(Zone(FieldShape.Ball, new Vector3(2f, 1f, 0f), 30f, ("outward", 0f), ("damage", 15f), ("lasts", 0.5f)));
        await Steps(40);
        var live = row.Live;
        await Until(() => live.crackLook.LinesOf(Element(live, name => name == "brick")).open > 0, "brick that took a third of what breaks it is cracked");
        Check(live.crackLook.LinesOf(Element(live, name => name == "steel")).open == 0, "steel is not");
        Check(row.StandingShare > 0.9999f, $"and nothing broke: {row.StandingShare}");
        row.Restore();
        await Steps(3);
        Check(live.crackLook.Open == 0, "it is as good as new");
    }

    /// <summary>A field holds a collapse in mid-air, and lets it go on.</summary>
    [Test]
    public async Task AFieldHoldsWhatFalls()
    {
        Ground();
        var frame = Stand(Frame());
        await Steps(5);
        CutColumns(frame);
        await Steps(12 + 20);
        float falls = Highest(frame);
        frame.Restore();
        await Steps(5);
        CutColumns(frame);
        await Steps(12);
        var zone = Zone(FieldShape.Ball, Vector3.Zero, 30f, ("outward", 0f), ("hold", true));
        AddChild(zone);
        await Steps(10);
        float high = Highest(frame);
        Check(zone.Moving > 0, "it holds something");
        await Steps(100);
        Check(Mathf.Abs(Highest(frame) - high) < 1e-3f, $"it hangs where it was: {high} and {Highest(frame)}");
        zone.Stop();
        await Steps(20);
        Check(Mathf.Abs(falls - high) > 0.3f && Mathf.Abs(Highest(frame) - falls) < 0.02f, $"let go it falls on as it did without: from {high} to {Highest(frame)}, not {falls}");
        await Steps(200);
        Check(Highest(frame) < high - 1f, $"to the ground: {Highest(frame)}");
    }

    /// <summary>Rubble at rest stays where it lies, unless the field is told to move it as well.</summary>
    [Test]
    public async Task AFieldMovesSettledRubbleOnlyWhenAsked()
    {
        Ground();
        var frame = Frame();
        frame.Set("merge_settled_after", 0f);
        Stand(frame);
        await Steps(5);
        CutColumns(frame);
        await Steps(500);
        int Lies() => frame.Live.bodies.all.Count(b => b.active && b.frozen);
        int lay = Lies();
        Check(lay > 0, "there is rubble at rest");
        var zone = Zone(FieldShape.Ball, Vector3.Zero, 30f, ("outward", 0f), ("lift", 30f));
        AddChild(zone);
        await Steps(10);
        Check(Lies() == lay, $"it stays: {Lies()} of {lay}");
        zone.Set("wakes_rubble", true);
        await Steps(10);
        Check(Lies() < lay, $"now it goes along: {Lies()} of {lay}");
    }

    /// <summary>Damage adds up in a single object, and a game can ask what there is at a place.</summary>
    [Test]
    public async Task AFieldBreaksObjects()
    {
        Ground();
        var column = Enter(Column(), new Vector3(3f, 0f, 0f));
        await UntilCut(column);
        var zone = Zone(FieldShape.Ball, Vector3.Zero, 20f, ("outward", 0f), ("damage", 0.5f), ("lasts", 0.2f), ("from_start", false));
        AddChild(zone);
        zone.Fire();
        await Steps(3);
        float now = zone.DamageAt(new Vector3(3f, 1f, 0f));
        Check(Mathf.Abs(now - 500f / 2f) < 1f, $"half of its damage in 0.1 s: {now}");
        await Steps(20);
        Check(!column.Live.IsBroken && column.Live.Damage > 0f, $"it is hurt: {column.Live.Damage} J");
        zone.Set("damage", 200f);
        zone.Fire();
        await Steps(30);
        Check(column.Live.IsBroken, "this is more than it can take");
    }
}
