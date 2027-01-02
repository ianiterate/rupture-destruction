using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>What the scene check finds, and that its fixes put it right.</content>
public partial class Suite
{
    static Node3D Level(params Node[] nodes)
    {
        var root = new Node3D { Name = "Level" };
        foreach (var node in nodes) root.AddChild(node);
        return root;
    }

    // The one finding about a node that says this, and if it can be fixed what is left after that.
    static void Finds(Node root, Node about, bool error, string says, bool fixes = false)
    {
        var one = RuptureChecker.Check(root).SingleOrDefault(f => f.Message.Contains(says, StringComparison.Ordinal));
        Check(one != null, $"it finds \"{says}\", not only: {string.Join(" | ", RuptureChecker.Check(root).Select(f => f.Message))}");
        Check(one.About == about && one.Error == error && one.CanFix == fixes, $"about {one.About?.Name}, {(one.Error ? "wrong" : "doubtful")}, fix {one.CanFix}: {one.Message}");
        if (!fixes) return;
        one.Fix(new PlainFixes());
        Check(!RuptureChecker.Check(root).Any(f => f.Message.Contains(says, StringComparison.Ordinal)), $"the fix puts it right: {says}");
    }

    /// <summary>A scene that is set up well has nothing to find.</summary>
    [Test]
    public static void CheckFindsNothingWhereAllIsWell()
    {
        var building = RuptureSamples.Building(1);
        building.BakeParts();
        var ball = new RigidBody3D();
        ball.AddChild(new CollisionShape3D { Shape = new SphereShape3D() });
        ball.AddChild(new RuptureStriker());
        var root = Level(building, RuptureSamples.Column(), RuptureSamples.Glass(), ball, new RuptureLimits(), new RuptureCharge());
        var found = RuptureChecker.Check(root);
        Check(found.Count == 0, string.Join(" | ", found.Select(f => f.Message)));
        root.Free();
    }

    /// <summary>A foundation box for a door that also reaches into the wall holds both, which is seldom meant.</summary>
    [Test]
    public static void CheckNamesABoxThatReachesIntoTheNeighbour()
    {
        static RuptureObject Slab(string name, float x, float wide)
        {
            var slab = new RuptureObject { Name = name, Position = new Vector3(x, 1.5f, 0f) };
            slab.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(wide, 3f, 0.25f) } });
            slab.Set("hold_together", true);
            return slab;
        }

        var box = new RuptureFoundationBox { Name = "Hinges", Position = new Vector3(2f, 1f, 0f), Scale = new Vector3(0.4f, 0.1f, 1f) };
        var root = Level(Slab("Wall", 0f, 4f), Slab("Door", 2.5f, 1f), box);
        Finds(root, box, false, "2 objects: Wall, Door");
        box.Position = new Vector3(2.4f, 1f, 0f);
        Check(!RuptureChecker.Check(root).Any(f => f.About == box), "it is in the door alone");
        root.Free();
    }

    /// <summary>More pieces than are made before something strikes them: the first blow on some would show as a hitch.</summary>
    [Test]
    public static void CheckNamesMorePiecesThanAreMadeAhead()
    {
        var limits = new RuptureLimits();
        var root = Level(limits);
        for (int i = 0; i < 4; i++)
        {
            var column = RuptureSamples.Column();
            column.Set("pieces", 400);
            column.Set("hold_together", true);
            column.Set("piece_life", 5f);
            root.AddChild(column);
        }

        Check(!RuptureChecker.Check(root).Any(f => f.Message.Contains("made before something strikes", StringComparison.Ordinal)), "they fit");
        limits.Set("pieces_ahead", 1000);
        Finds(root, limits, false, "about 1600 pieces");
        root.Free();
        // (A wall of brick of 4 x 3 m has some 850, whatever Pieces says: four do not fit.)
        root = Level(new RuptureLimits());
        for (int i = 0; i < 4; i++) root.AddChild(GD.Load<PackedScene>(BenchWall).Instantiate());
        Check(RuptureChecker.Check(root).Any(f => f.Message.Contains("only 3000 are made before", StringComparison.Ordinal)), "four brick walls do not fit");
        root.Free();
    }

    /// <summary>A building that is not baked, one that was changed since, and a part that hangs in the air.</summary>
    [Test]
    public static void CheckFindsWhatABuildingLacks()
    {
        var building = RuptureSamples.Building(1);
        var root = Level(building, new RuptureBuilding { Name = "Empty" });
        Finds(root, root.GetNode("Empty"), true, "put its parts under it");
        Finds(root, building, true, "it is not baked", fixes: true);
        var wall = building.GetNode<MeshInstance3D>("Storey1/Back");
        var stood = wall.Position;
        wall.Position += new Vector3(0f, 0f, -3f);
        Finds(root, wall, false, "touch nothing");
        Finds(root, building, false, "changed since it was baked", fixes: true);
        Finds(root, building, false, "Back");
        wall.Position = stood;
        Finds(root, building, false, "changed since it was baked", fixes: true);
        building.GroundHeight = 0f;
        foreach (var part in building.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<Node3D>()) part.Position += Vector3.Up;
        building.BakeParts();
        Check(!RuptureChecker.IsOutOfDate(building), "a bake knows what it was made from");
        root.Free();
    }

    /// <summary>What an object lacks: its mesh, a saved cut of now, room for its settings.</summary>
    [Test]
    public static void CheckFindsWhatAnObjectLacks()
    {
        var empty = new RuptureObject { Name = "Empty" };
        var sheet = new RuptureObject { Name = "Sheet" };
        sheet.AddChild(new MeshInstance3D { Mesh = new PlaneMesh() });
        sheet.Set("close_holes", false);
        var column = RuptureSamples.Column();
        column.Set("pieces", 400);
        var root = Level(empty, sheet, column);
        Finds(root, empty, true, "it has no mesh");
        Finds(root, sheet, false, "Close Holes is off", fixes: true);
        column.Set("pieces", 20);
        column.SaveCut();
        column.Set("pieces", 30);
        Finds(root, column, false, "its saved cut was made before", fixes: true);
        column.Set("use_break_region", true);
        column.Set("break_region", new Aabb(new Vector3(20f, 0f, 0f), Vector3.One));
        Finds(root, column, false, "Break Region lies outside");
        root.Free();
    }

    /// <summary>What strikes and what helps: nothing to strike with, nothing held, two of what there should be one of.</summary>
    [Test]
    public static void CheckFindsWhatStrikersLack()
    {
        var body = new RigidBody3D { Name = "Ball", Freeze = true };
        var striker = new RuptureStriker { Name = "Striker" };
        body.AddChild(striker);
        var lost = new RuptureStriker { Name = "Lost" };
        var charge = new RuptureCharge { Name = "Dud" };
        charge.Set("energy", 0f);
        var ball = new RuptureCarver { Name = "Ball shape" };
        ball.AddChild(new MeshInstance3D { Mesh = new SphereMesh() });
        var second = new RuptureLimits { Name = "Second" };
        var box = new RuptureFoundationBox { Name = "Box", Position = new Vector3(50f, 0f, 0f) };
        var root = Level(body, lost, charge, ball, new RuptureLimits(), second, box, RuptureSamples.Glass(), new RuptureSounds { Name = "Silent" }, new RuptureElement { Name = "Mark" }, new RuptureDecoration { Name = "Icing" });
        Finds(root, striker, true, "has no CollisionShape3D");
        Finds(root, striker, false, "is frozen", fixes: true);
        Finds(root, lost, true, "put it under the RigidBody3D");
        Finds(root, charge, true, "no energy");
        Finds(root, ball, false, "triangles");
        Finds(root, second, false, "2 nodes of the kind RuptureLimits");
        Finds(root, box, false, "it holds nothing");
        box.Position = Vector3.Zero;
        Check(!RuptureChecker.Check(root).Any(f => f.About == box), "it reaches into the pane now");
        Finds(root, root.GetNode("Silent"), false, "no sounds in it");
        Finds(root, root.GetNode("Mark"), false, "there is none above it");
        Finds(root, root.GetNode("Icing"), false, "only inside a RuptureBuilding");
        root.Free();
    }

    /// <summary>The parts of a building whose middle is in a foundation box stay up, whatever is taken from under them.</summary>
    [Test]
    public async System.Threading.Tasks.Task FoundationBoxHoldsPartsOfABuilding()
    {
        Ground();
        var building = RuptureSamples.Building(1);
        var box = new RuptureFoundationBox { Name = "Rock", Position = new Vector3(0f, 3.375f, 0f) };
        box.Set("size", new Vector3(1f, 0.5f, 1f));
        building.AddChild(box);
        building.BakeParts();
        Enter(building, Vector3.Zero);
        await Steps(2);
        building.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1f, 0f)), new Vector3(20f, 0.5f, 20f));
        await Steps(150);
        Check(building.StandingShare is > 0.3f and < 0.8f, $"its roof hangs in the box, its walls fell or hang from that: {building.StandingShare}");
    }

    /// <summary>What ends in the frame it began in, before Rupture itself has come into the scene, leaves nothing behind for what comes after it.</summary>
    [Test]
    public async Task WhatEndsBeforeRuptureCameInLeavesNothingBehind()
    {
        int heard = GetTree().GetSignalConnectionList(SceneTree.SignalName.NodeAdded).Count;
        var gone = Stand(Frame());
        Check(!RuptureLoop.Instance.IsInsideTree(), "it comes in at the end of the frame");
        Check(UnityEngine.Host.all.Count > 0, "the building has bodies");
        gone.Free();
        RuptureLoop.Instance.Free();
        Check(RuptureLoop.Instance is null, "there is none");
        Check(UnityEngine.Host.all.Count == 0, $"and no body of it: {UnityEngine.Host.all.Count}");
        Check(GetTree().GetSignalConnectionList(SceneTree.SignalName.NodeAdded).Count == heard, "nor does it hear of new nodes");
        var next = Stand(Frame());
        await Steps(5);
        Check(RuptureLoop.Instance.IsInsideTree() && next.StandingShare > 0.99f, "the next one stands");
    }

    /// <summary>Rupture leaves the scene without an error in the console.</summary>
    [Test]
    public async Task RuptureLeavesQuietly()
    {
        var wrong = new ErrorCount();
        OS.AddLogger(wrong);
        try
        {
            var gone = Stand(Frame());
            await Steps(5);
            gone.Free();
            RuptureLoop.Instance.Free();
            Check(RuptureLoop.Instance is null, "there is none");
            Check(wrong.All.Count == 0, string.Join("; ", wrong.All));
        }
        finally { OS.RemoveLogger(wrong); }
    }
}
