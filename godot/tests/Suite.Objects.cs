using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Single objects that break, and the blade that cuts them.</content>
public partial class Suite
{
    // A column of stone 3 m tall, 0.6 m across, on the ground.
    static RuptureObject Column(string matter = "concrete")
    {
        var column = new RuptureObject { Name = "Column", Matter = RuptureMatter.Preset(matter) };
        column.AddChild(new MeshInstance3D { Name = "Shaft", Mesh = new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.3f, Height = 3f, RadialSegments = 24, Rings = 1 }, Position = new Vector3(0f, 1.5f, 0f), MaterialOverride = grey });
        return column;
    }

    static RuptureObject Vase()
    {
        var vase = new RuptureObject { Name = "Vase", Moves = true, Matter = RuptureMatter.Preset("glass") };
        vase.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.1f, Height = 0.4f, RadialSegments = 16, Rings = 1 }, MaterialOverride = grey });
        return vase;
    }

    T Enter<T>(T node, Vector3 at)
        where T : Node3D
    {
        node.Position = at;
        AddChild(node);
        return node;
    }

    // It is cut beside the game, in its own time: so by the clock, not in steps.
    async Task Until(Func<bool> so, string what)
    {
        var clock = Stopwatch.StartNew();
        while (!so() && clock.Elapsed.TotalSeconds < 60) await Steps(1);
        Check(so(), what);
    }

    Task UntilCut(RuptureObject one) => Until(() => one.IsReady, "it is cut");

    // Everything loose of an object, in the world.
    static List<UnityEngine.Rigidbody> Loose(RuptureObject one)
    {
        var bodies = new List<UnityEngine.Rigidbody>();
        foreach (var body in one.Live.Pieces) if (body) bodies.Add(body);
        return bodies;
    }

    /// <summary>It weighs what its mesh and its matter make it weigh, at the size it has in the scene.</summary>
    [Test]
    public void ObjectWeighsWhatItsSizeMakesIt()
    {
        var column = Column();
        column.Scale = new Vector3(2f, 1f, 1f);
        Enter(column, Vector3.Zero);
        // (Of 24 sides: a little less than round.)
        float wanted = 24f * 0.5f * 0.3f * 0.3f * Mathf.Sin(Mathf.Tau / 24f) * 3f * 2f * 2400f;
        Check(Mathf.Abs(column.Mass - wanted) < wanted * 0.01f, $"{wanted:F0} kg wanted, {column.Mass:F0} found");
    }

    /// <summary>A ball takes the foot out of a column: some of it comes loose, and the rest falls over.</summary>
    [Test]
    public async Task BallBreaksAColumn()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        var shaft = column.GetChild<MeshInstance3D>(0);
        await UntilCut(column);
        int told = 0;
        column.Broken += _ => told++;
        Check(shaft.Layers == 1, "it is drawn as the game made it");
        Ball(new Vector3(0f, 0.7f, 4f), new Vector3(0f, 0f, -14f), 800f);
        await Steps(150);
        Check(column.IsBroken && told == 1, $"it broke, and said so once: {told}");
        Check(shaft.Layers == 0, "its pieces are drawn in its place");
        Check(column.LoosePieces > 0, $"pieces came loose: {column.LoosePieces}");
        float highest = 0f;
        foreach (var held in column.Live.Held.objects) if (held) highest = Mathf.Max(highest, held.GetComponent<UnityEngine.Renderer>().bounds.max.y);
        Check(highest < 2.6f, $"what stood on it came down: {highest}");
        Check(highest > 0.05f, $"and lies on the ground: {highest}");
    }

    /// <summary>A light ball that is too slow leaves it whole.</summary>
    [Test]
    public async Task WeakBlowLeavesItWhole()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        await UntilCut(column);
        var ball = Ball(new Vector3(0f, 1.5f, 2f), new Vector3(0f, 0f, -2f), 5f, false);
        await Steps(60);
        Check(!column.IsBroken, "it stands");
        Check(ball.LinearVelocity.Z > -0.5f, $"the ball was stopped: {ball.LinearVelocity.Z}");
        Check(column.ApplyDamage(column.BreakEnergy, new Vector3(0f, 1.5f, 0f), Vector3.Zero), "a real blow breaks it");
    }

    /// <summary>Of many objects that wait to be cut, the one that is struck or asked for goes first.</summary>
    [Test]
    public async Task WhatIsStruckBeforeItIsCutGoesFirst()
    {
        var all = new RuptureObject[60];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = Column();
            all[i].Set("pieces", 1000);
            Enter(all[i], new Vector3(i * 2f, 0f, 0f));
        }

        var (struck, asked, last) = (all[^1], all[^2], all[^3]);
        Check(struck.ApplyDamage(struck.BreakEnergy, struck.Position, Vector3.Zero) && !struck.IsBroken, "the blow is enough, and waits for the cut");
        await Until(() => struck.IsBroken, "it breaks once it is cut");
        Check(!last.IsReady, "those beside it still wait for their turn");
        asked.CutNext();
        await UntilCut(asked);
        Check(!last.IsReady, "and so they do when one is asked for");
        last.Break(last.Position);
        Check(last.IsBroken, "what has to break now is cut now");
        await Until(() => all.All(one => one.IsReady), "all of them are cut in the end");
    }

    /// <summary>A vase falls off a table, breaks on the ground, and stands on the table again when it is put back.</summary>
    [Test]
    public async Task VaseFallsAndBreaks()
    {
        Ground();
        var vase = Vase();
        vase.Set("hold_together", false);
        vase.Set("pieces", 20);
        Enter(vase, new Vector3(1f, 3f, 2f));
        await Steps(15);
        Check(vase.Position.Y < 2.9f && Mathf.IsEqualApprox(vase.Position.X, 1f), $"its node falls with it: {vase.Position}");
        await Until(() => vase.IsBroken, "it broke");
        await Steps(100);
        Check(vase.LoosePieces > 10, $"into pieces: {vase.LoosePieces}");
        // (Bodies may sink 2 cm into one another, the engine's own margin, and a little more under a load.)
        foreach (var piece in Loose(vase)) Check(piece.worldCenterOfMass.y is > -0.035f and < 0.3f, $"which lie on the ground: {piece.worldCenterOfMass.y}");
        Check(RuptureObject.RestoreAll() == 1, "it is put back");
        await Steps(1);
        Check(!vase.IsBroken && Loose(vase).Count == 0 && vase.Position.Y > 2.9f, $"whole, where it stood: {vase.Position}");
        Check(vase.GetChild<MeshInstance3D>(0).Layers == 1, "and is seen");
    }

    /// <summary>The pieces of an object fill it: they weigh what it weighed and lie within it.</summary>
    [Test]
    public async Task PiecesFillTheObject()
    {
        Ground();
        var column = Column();
        column.Set("hold_together", false);
        Enter(column, new Vector3(3f, 0f, 1f));
        await UntilCut(column);
        float mass = 0f;
        column.Break(new Vector3(3f, 1.5f, 1f));
        foreach (var piece in Loose(column))
        {
            mass += piece.mass;
            var box = piece.GetComponent<UnityEngine.Renderer>().bounds;
            Check(box.min.x > 2.69f && box.max.x < 3.31f && box.min.z > 0.69f && box.max.z < 1.31f && box.min.y > -0.01f && box.max.y < 3.01f, $"a piece is outside: {box}");
        }

        Check(Mathf.Abs(mass - column.Mass) < column.Mass * 0.02f, $"{column.Mass:F0} kg, its pieces {mass:F0}");
    }

    // The pieces of a column that broke, and which of them are drawn as one mesh.
    async Task<(int all, int together)> Drawn(RuptureObject column, Material look)
    {
        column.GetChild<MeshInstance3D>(0).MaterialOverride = look;
        column.Set("hold_together", false);
        Enter(column, Vector3.Zero);
        await UntilCut(column);
        column.Break(new Vector3(0f, 1.5f, 0f));
        await Steps(5);
        var pieces = Loose(column).Select(p => p.GetComponent<UnityEngine.MeshRenderer>()).ToList();
        return (pieces.Count, pieces.Count(p => p.IsTogether));
    }

    /// <summary>The pieces of one object are drawn as one mesh, also when they have moved, and a piece that changes leaves it.</summary>
    [Test]
    public async Task PiecesAreDrawnTogether()
    {
        Ground();
        var column = Column();
        var (all, together) = await Drawn(column, grey);
        Check(all > 5 && together == all, $"{together} of {all} pieces are drawn together");
        await Steps(50);
        var one = Loose(column)[0].GetComponent<UnityEngine.MeshRenderer>();
        var mesh = one.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
        mesh.SetVertices(mesh.vertices.Select(v => v * 0.5f).ToArray());
        await Steps(2);
        Check(!one.IsTogether, "one that got another shape is drawn by itself");
        Check(Loose(column).Count(p => p.GetComponent<UnityEngine.MeshRenderer>().IsTogether) == all - 1, "and the others as they were");
        column.QueueFree();
        await Steps(3);
    }

    /// <summary>What would look different as part of one mesh is drawn piece by piece: what is seen through, and shaders of the game's own.</summary>
    [Test]
    public async Task SomePiecesAreDrawnByThemselves()
    {
        Ground();
        var looks = new Material[] { new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha }, new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial;" } } };
        foreach (var look in looks)
        {
            var column = Column();
            var (all, together) = await Drawn(column, look);
            Check(all > 5 && together == 0, $"{look.GetType().Name}: {together} of {all} pieces are drawn together");
            column.Free();
            await Steps(2);
        }
    }

    /// <summary>What is fixed at its top hangs on there when its foot is gone.</summary>
    [Test]
    public async Task FoundationBoxHoldsItUp()
    {
        Ground();
        var hung = Enter(Column(), Vector3.Zero);
        Enter(new RuptureFoundationBox { Name = "Fixed" }, new Vector3(0f, 3f, 0f));
        await UntilCut(hung);
        hung.Strike(new Vector3(0f, 0.2f, 0f), Vector3.Zero, hung.BreakEnergy);
        await Steps(100);
        float highest = 0f;
        foreach (var held in hung.Live.Held.objects) if (held) highest = Mathf.Max(highest, held.GetComponent<UnityEngine.Renderer>().bounds.max.y);
        Check(hung.IsBroken && highest > 2.99f, $"its top is where it was: {highest}");
    }

    /// <summary>What is fixed at its top is sliced through: the part above the cut hangs on there, the part below it falls.</summary>
    [Test]
    public async Task FoundationBoxHoldsWhatIsSliced()
    {
        Ground();
        var hung = Enter(Column(), new Vector3(0f, 2f, 0f));
        Enter(new RuptureFoundationBox { Name = "Fixed" }, new Vector3(0f, 5f, 0f));
        await UntilCut(hung);
        Check(hung.Slice(new Plane(Vector3.Up, 3.5f), 0f) == 2, "it is cut in two");
        await Steps(100);
        float highest = 0f, lowest = float.MaxValue;
        foreach (var part in Loose(hung))
        {
            var box = part.GetComponent<UnityEngine.Renderer>().bounds;
            (highest, lowest) = (Mathf.Max(highest, box.max.y), Mathf.Min(lowest, box.min.y));
        }

        Check(highest > 4.99f && lowest < 0.05f, $"the upper part hangs, the lower one lies: {highest}, {lowest}");
    }

    /// <summary>A column is sliced along a plane, and its upper part slides off.</summary>
    [Test]
    public async Task SliceMakesTwoParts()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        int told = 0;
        column.Sliced += parts => told = parts;
        await Steps(2);
        Check(column.Slice(new Plane(Vector3.Up, 5f), 0f) == 0 && !column.IsBroken, "a plane that misses it cuts nothing");
        var slope = new Vector3(0f, 1f, 1f).Normalized();
        Check(column.Slice(new Plane(slope, new Vector3(0f, 1.5f, 0f)), 0.5f) == 2 && told == 2, $"two parts: {told}");
        float mass = 0f, top = 0f;
        foreach (var part in Loose(column)) mass += part.mass;
        Check(Mathf.Abs(mass - column.Mass) < column.Mass * 0.01f, $"they weigh what it weighed: {mass}, {column.Mass}");
        await Steps(150);
        foreach (var part in Loose(column)) top = Mathf.Max(top, part.GetComponent<UnityEngine.Renderer>().bounds.max.y);
        Check(top < 2.5f, $"the upper one slid off: {top}");
    }

    /// <summary>Markers under an object are the planes it is cut along: two of them make three parts, at their heights.</summary>
    [Test]
    public static void MarkersAreItsCuts()
    {
        var column = Column();
        column.Set("own_style", true);
        column.Set("pattern", (int)FracturePattern.Slices);
        foreach (float y in new[] { 1f, 2.2f }) column.AddChild(new Marker3D { Position = new Vector3(0f, y, 0f) });
        var sample = column.Sample();
        var cut = sample.Cutting.CutToSave().arrays;
        cut.Sort((a, b) => a.Centre.y.CompareTo(b.Centre.y));
        Check(cut.Count == 3, $"three parts: {cut.Count}");
        // (Seen from the mesh, whose middle is 1.5 m up.)
        Check(Mathf.Abs(cut[0].Centre.y + 1f) < 0.01f && Mathf.Abs(cut[2].Centre.y - 1.1f) < 0.01f, $"at their heights: {cut[0].Centre.y}, {cut[2].Centre.y}");
        UnityEngine.Object.DestroyImmediate(sample.gameObject);
        column.Free();
    }

    /// <summary>A blade that moves through a column cuts it, once.</summary>
    [Test]
    public async Task SawCutsAColumn()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        var saw = new RuptureSaw { Size = new Vector3(1f, 0.05f, 1f) };
        saw.Set("plane_axis", 1);
        int heard = 0;
        saw.CutMade += n => heard = n;
        Enter(saw, new Vector3(2f, 1f, 0f));
        await Steps(3);
        Check(saw.Cuts == 0, "it cuts nothing it does not touch");
        for (int i = 0; i < 40; i++) { saw.Position += Vector3.Left * 0.1f; await Steps(1); }
        await Until(() => column.IsBroken, "it is cut");
        Check(column.LoosePieces == 2, $"it is in two: {column.LoosePieces}");
        Check(saw.Cuts is >= 1 and < 4 && heard == saw.Cuts, $"cuts: {saw.Cuts}, heard {heard}");
        float seam = 10f;
        foreach (var part in Loose(column)) seam = Mathf.Min(seam, part.GetComponent<UnityEngine.Renderer>().bounds.max.y);
        Check(Mathf.Abs(seam - 1f) < 0.1f, $"where the blade went: {seam}");
    }

    /// <summary>A blade takes a slot out of the columns of a building, and what stood on them falls.</summary>
    [Test]
    public async Task SawCutsABuilding()
    {
        Ground();
        var frame = Stand(Frame());
        var saw = new RuptureSaw { Size = new Vector3(6f, 0.1f, 1f) };
        saw.Set("plane_axis", 1);
        Enter(saw, new Vector3(0f, 1.2f, 5f));
        for (int i = 0; i < 100; i++) { saw.Position += Vector3.Forward * 0.1f; await Steps(1); }
        await Steps(100);
        Check(saw.Cuts > 0, "it cuts");
        Check(frame.StandingShare < 0.3f, $"the frame comes down: {frame.StandingShare}");
    }

    /// <summary>A blade cuts a column at whatever height it goes through it, and not only near the middle of one of its pieces.</summary>
    [Test]
    public async Task BladeCutsColumnAtAnyHeight()
    {
        var saw = new RuptureSaw { Size = new Vector3(2f, 0.03f, 2f) };
        saw.Set("plane_axis", (int)BladeAxis.Y);
        AddChild(saw);
        var missed = new List<string>();
        for (float high = 0.15f; high < 2.9f; high += 0.25f)
        {
            var column = new RuptureBuilding { Name = "Column" };
            Part(column, "Post", new Vector3(0f, 1.5f, 0f), new Vector3(0.35f, 3f, 0.35f));
            Stand(column);
            saw.Position = new Vector3(0f, 20f, 0f);
            await Steps(2);
            saw.Position = new Vector3(0f, high, 0f);
            if (!saw.Cut(column)) missed.Add($"{high:0.00}");
            column.QueueFree();
            await Steps(1);
        }

        Check(missed.Count == 0, $"it went through without cutting at {string.Join(", ", missed)} m");
    }

    /// <summary>Every setting of an object has a tooltip, and a scene keeps only those that were changed.</summary>
    [Test]
    public static void ObjectSettingsAreExplained()
    {
        foreach (var node in new RuptureNode[] { new RuptureObject(), new RuptureSaw(), new RuptureFoundationBox() })
        {
            var names = new HashSet<string>();
            foreach (var one in node._GetPropertyList())
            {
                var usage = (PropertyUsageFlags)one["usage"].AsInt32();
                string name = one["name"].AsString();
                Check(name != "More", $"every setting of {node.GetType().Name} has its heading");
                if (usage.HasFlag(PropertyUsageFlags.Group)) continue;
                Check(names.Add(name), $"{name} is there twice");
                Check(!string.IsNullOrEmpty(node.Describe(name)), $"{name} has no tooltip");
                Check(!usage.HasFlag(PropertyUsageFlags.Storage), $"{name} is kept though nobody changed it");
            }

            Check(names.Count > 1, $"they are all there: {names.Count}");
            node.Free();
        }

        var region = new Aabb(new Vector3(-1f, 0f, -2f), new Vector3(2f, 1f, 4f));
        var thing = new RuptureObject();
        thing.Set("break_region", region);
        Check(thing.Get("break_region").AsAabb().IsEqualApprox(region), "a box is taken as it is");
        thing.Free();
    }
}
