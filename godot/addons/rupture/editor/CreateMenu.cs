#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;
using Rupture.Samples;

namespace Rupture.EditorSide;

/// <summary>The Rupture menu above the 3D view: ready-made things to break, and every tool, put in the scene with one click.</summary>
[Tool]
public partial class CreateMenu : MenuButton
{
    const float Ahead = 12f;        // how far before the camera a thing is put when it does not look at the ground, m

    readonly List<Action> does = new();
    SceneEdits edits;
    UpdateDialog updates;

    /// <summary>Makes the menu.</summary>
    /// <param name="edits">What it changes the scene with.</param>
    /// <param name="updates">What tells of a newer version.</param>
    /// <returns>It.</returns>
    internal static CreateMenu For(SceneEdits edits, UpdateDialog updates)
    {
        var menu = new CreateMenu { edits = edits, updates = updates, Text = "Rupture", TooltipText = "Puts something to break, or something to break it with, into the scene." };
        menu.Fill();
        menu.GetPopup().IdPressed += id => menu.does[(int)id]();
        return menu;
    }

    void Fill()
    {
        Heading("To try it with");
        Offers("Sample Building", () => RuptureSamples.Building(), "A small building with walls and windows. Press Bake on it.");
        Offers("Sample Tower", () => RuptureSamples.Tower(), "Twelve storeys on a concrete frame. Press Bake on it.");
        Offers("Sample Column", RuptureSamples.Column, "A stone column that breaks where it is thin.");
        Offers("Sample Glass", RuptureSamples.Glass, "A pane that breaks in a web round where it is hit.");
        Heading("Make what is selected");
        Entry("A Building", () => Wrap(NewBuilding), "Puts a RuptureBuilding round the selected node: each mesh under it is a part of the building.");
        Entry("A Breakable Object", () => Wrap(() => new RuptureObject { Name = "Breakable" }), "Puts a RuptureObject round each selected mesh.");
        Entry("A Wall in Layers", () => Wrap(() => new RuptureLayers { Name = "Layers", Layers = RuptureLayers.Usual() }), "Puts a RuptureLayers round each selected wall: tiles on plaster on brick, to change as you like.");
        Entry("Meltable", Melt, "Puts a RuptureMeltable round each selected mesh, or under a selected RuptureObject.");
        Entry("Dentable", Dent, "Puts a RuptureDentable under each selected body: a car, a container, a lamp post of metal that dents and never breaks.");
        Heading("What breaks");
        Offers("Ball", Ball, "A steel ball of 500 kg. Give it a speed, or hang it on a joint.");
        Offers("Saw", () => new RuptureSaw { Name = "Saw" }, "A blade that cuts what it runs through.");
        Offers("Cutter", Cutter, "Cuts its own shape out of what it touches.");
        Offers("Charge", () => new RuptureCharge { Name = "Charge" }, "A blast.");
        Offers("Flame", () => new RuptureFlame { Name = "Flame" }, "Heats what is near, until it bends, melts or gives way.");
        Offers("Wind", () => new RuptureWindBox { Name = "Wind" }, "A box in which it blows.");
        Offers("Twister", () => new RuptureTwister { Name = "Twister" }, "A column of air that lifts what is loose.");
        Offers("Touch", () => new RuptureTouch { Name = "Touch" }, "Lets go of whatever it touches.");
        Heading("Fields");
        Offers("Shockwave", () => Field("Shockwave", FieldKinds.Shockwave), "A wave that goes out from its middle: it breaks glass and brick, and throws what is loose. Call Fire on it.");
        Offers("Earthquake", () => Field("Earthquake", FieldKinds.Earthquake), "Twelve seconds of strong shaking, far around. Call Fire on it.");
        Offers("Gust", () => Field("Gust", FieldKinds.Gust), "A gust that sweeps through a box and takes along what is loose. Call Fire on it.");
        Offers("Weak Zone", () => Field("WeakZone", FieldKinds.WeakZone), "A box in which everything loses most of its strength: put it round the foot of a building, and call Fire on it.");
        Offers("Hold in Mid-Air", () => Field("HoldInMidAir", FieldKinds.Hold), "Stops everything loose in mid-air for three seconds. Call Fire on it.");
        Heading("For the scene");
        Offers("Foundation Box", () => new RuptureFoundationBox { Name = "Foundation" }, "What is in it stands firm.");
        Offers("Bullet Marks", () => new RuptureBulletMarks { Name = "BulletMarks" }, "How many bullet marks there are, how large, and which strikers leave them.");
        Offers("Dust", () => new RuptureDustCloud { Name = "Dust" }, "Dust and chips for all that breaks.");
        Offers("Sounds", () => new RuptureSounds { Name = "Sounds" }, "A sound for all that breaks, by what it is made of.");
        Offers("Watcher", () => new RuptureWatcher { Name = "Watcher" }, "Signals for every break, strike and blast: for a score or a shaking camera.");
        Offers("Replay", () => new RuptureReplay { Name = "Replay" }, "Records what happens, and plays it back.");
        Offers("Small Debris", () => new RuptureSmallDebris { Name = "SmallDebris" }, "How many small bits there may be, where they land and how they go.");
        Offers("Limits", () => new RuptureLimits { Name = "Limits" }, "How much may move at once, in all of the scene.");
        Offers("Repeat", () => new RuptureRepeat { Name = "Repeat" }, "The same blows bring the same collapse every time.");
        Heading("What it costs");
        Entry("Benchmark Objects", () => BenchScene.Play(false), "Plays a scene of its own: blocks of concrete, more of them each time, all broken in one frame. Says what that costs on this computer.");
        Entry("Benchmark Buildings", () => BenchScene.Play(true), "The same with towers of twelve storeys.");
        Entry("Benchmark Selected", Measure, "The same with copies of the selected RuptureObject or RuptureBuilding.");
        Heading("For an AI coding agent");
        Entry("Install AI Skills", RuptureSkills.InstallAndSay, $"Copies the skills that tell an agent how to work with Rupture to {RuptureSkills.DefaultFolder} in the project folder.");
        Heading("This version");
        Entry("Updates", () => updates.Open(), "Which version of Rupture this is, and whether there is a newer one.");
    }

    void Heading(string text) => GetPopup().AddSeparator(text);

    void Offers(string name, Func<Node> make, string says) => Entry(name, () => Add(make()), says);

    void Entry(string name, Action does, string says)
    {
        var list = GetPopup();
        list.AddItem(name, this.does.Count);
        list.SetItemTooltip(list.ItemCount - 1, says);
        this.does.Add(does);
    }

    // (A building that a game's own code makes, and one in a scene that is there already, are as they were.)
    static RuptureBuilding NewBuilding()
    {
        var made = new RuptureBuilding { Name = "Building", GlassPieces = 20 };
        made.Asks<Baked.BakedBuilding>().looseBricksFall = true;
        return made;
    }

    static RigidBody3D Ball()
    {
        const float Radius = 0.25f;
        var ball = new RigidBody3D { Name = "Ball", Mass = 500f, ContinuousCd = true };
        ball.AddChild(new MeshInstance3D { Name = "Look", Mesh = new SphereMesh { Radius = Radius, Height = 2f * Radius, Material = RuptureSamples.Look("steel") } });
        ball.AddChild(new CollisionShape3D { Name = "Shape", Shape = new SphereShape3D { Radius = Radius } });
        ball.AddChild(new RuptureStriker { Name = "Striker" });
        return ball;
    }

    static RuptureZone Field(string name, Action<RuptureField> kind)
    {
        var zone = new RuptureZone { Name = name };
        kind(zone.Asks<RuptureField>());
        return zone;
    }

    static RuptureCarver Cutter()
    {
        var cutter = new RuptureCarver { Name = "Cutter" };
        cutter.AddChild(new MeshInstance3D { Name = "Shape", Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 2f, RadialSegments = 20, Rings = 0 } });
        return cutter;
    }

    // Under the node that is selected, else under the scene's own; where the middle of the view meets the ground.
    void Add(Node made)
    {
        if (SceneEdits.Root is not { } root) { made.Free(); SceneEdits.Complain("Open or make a 3D scene first."); return; }
        var chosen = EditorInterface.Singleton.GetSelection().GetTopSelectedNodes();
        var parent = chosen.Count == 1 && chosen[0] is Node3D and not RuptureNode ? chosen[0] : root;
        if (parent == root && made is Node3D placed) placed.Position = InView();
        edits.Put(parent, made);
        SceneEdits.Choose(made);
    }

    static Vector3 InView()
    {
        var eye = EditorInterface.Singleton.GetEditorViewport3D(0).GetCamera3D();
        var from = eye.GlobalPosition;
        var way = -eye.GlobalBasis.Z;
        var at = new Plane(Vector3.Up, 0f).IntersectsRay(from, way) is { } ground && ground.DistanceTo(from) < 10f * Ahead ? ground : from + way * Ahead;
        return at.Snapped(Vector3.One * 0.1f);
    }

    // Puts a node of ours round each one that is selected, in its place.
    void Wrap(Func<Node3D> make)
    {
        foreach (var chosen in Chosen(one => one is not RuptureNode))
        {
            var round = make();
            edits.PutRound(round, chosen);
            SceneEdits.Choose(round);
        }
    }

    void Melt()
    {
        var broken = Chosen(one => one is RuptureObject, complains: false);
        if (broken.Count == 0) { Wrap(() => new RuptureMeltable { Name = "Meltable" }); return; }
        foreach (var one in broken)
        {
            var made = new RuptureMeltable { Name = "Meltable" };
            edits.Put(one, made);
            SceneEdits.Choose(made);
        }
    }

    static void Measure()
    {
        var chosen = EditorInterface.Singleton.GetSelection().GetTopSelectedNodes();
        if (chosen.Count == 1 && chosen[0] is RuptureObject or RuptureBuilding) BenchScene.Play((Node3D)chosen[0]);
        else SceneEdits.Complain("Select one RuptureObject or RuptureBuilding first.");
    }

    void Dent()
    {
        var bodies = new List<PhysicsBody3D>();
        foreach (var one in EditorInterface.Singleton.GetSelection().GetTopSelectedNodes()) if (one is PhysicsBody3D body) bodies.Add(body);
        if (bodies.Count == 0) SceneEdits.Complain("Select a body first: the RigidBody3D or StaticBody3D that is to dent.");
        foreach (var body in bodies)
        {
            var made = new RuptureDentable { Name = "Dentable" };
            edits.Put(body, made);
            SceneEdits.Choose(made);
        }
    }

    // (The scene's own root cannot have anything put round it.)
    static List<Node3D> Chosen(Predicate<Node3D> fits, bool complains = true)
    {
        var all = new List<Node3D>();
        foreach (var one in EditorInterface.Singleton.GetSelection().GetTopSelectedNodes())
            if (one is Node3D node && node != SceneEdits.Root && fits(node)) all.Add(node);
        if (all.Count == 0 && complains) SceneEdits.Complain("Select a mesh, or the node your meshes are under, first. It cannot be the root of the scene.");
        return all;
    }
}
#endif
