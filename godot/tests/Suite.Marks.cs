using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Bullet marks, cracks and dents: on a building, on an object, and on what is the game's own.</content>
public partial class Suite
{
    /// <summary>What a ray met can be asked for: an object, a building, a part that fell off it. Anything else is neither.</summary>
    [Test]
    public async Task ARayTellsWhatItMet()
    {
        Ground();
        var column = Enter(Column(), new Vector3(20f, 0f, 0f));
        var building = Stand(Frame());
        await UntilCut(column);
        await Until(() => building.IsReady, "the building stands");
        Vector3 over = new(20f, 1f, 5f), slab = new(0f, 20f, 0f);
        var met = Shot(over, over with { Z = -5f })["rid"].AsRid();
        Check(RuptureObject.Of(met) == column && RuptureBuilding.Of(met) == null, "the column");
        met = Shot(slab, slab with { Y = 1f })["rid"].AsRid();
        Check(RuptureBuilding.Of(met) == building && RuptureObject.Of(met) == null, "the building");
        met = Shot(new Vector3(10f, 1f, 0f), new Vector3(10f, -1f, 0f))["rid"].AsRid();
        Check(RuptureBuilding.Of(met) == null && RuptureObject.Of(met) == null, "the ground is neither");
        CutColumns(building);
        await Steps(30);
        met = Shot(slab, slab with { Y = 0.5f })["rid"].AsRid();
        Check(RuptureBuilding.Of(met) == building, "a floor that falls is still of its building");
    }

    Godot.Collections.Dictionary Shot(Vector3 from, Vector3 to) => GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));

    static MeshInstance3D Skin(Vector3 size) => new() { Name = "Skin", Mesh = new Godot.BoxMesh { Size = size }, MaterialOverride = grey };

    // A box of 2 m of the game's own.
    static T Own<T>(string name, Vector3 at)
        where T : PhysicsBody3D, new()
    {
        var body = new T { Name = name, Position = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 2f } });
        body.AddChild(Skin(Vector3.One * 2f));
        return body;
    }

    // A pane of 2 m in a frame of concrete.
    static RuptureBuilding Window(int parts)
    {
        var made = new RuptureBuilding { Name = "Window", GlassPieces = parts };
        Part(made, "Sill", new Vector3(0f, 0.25f, 0f), new Vector3(3f, 0.5f, 0.2f));
        Part(made, "Left", new Vector3(-1.25f, 1.5f, 0f), new Vector3(0.5f, 2f, 0.2f));
        Part(made, "Right", new Vector3(1.25f, 1.5f, 0f), new Vector3(0.5f, 2f, 0.2f));
        Part(made, "Lintel", new Vector3(0f, 2.65f, 0f), new Vector3(3f, 0.3f, 0.2f));
        Part(made, "Pane", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 2f, 0.02f), "glass");
        return made;
    }

    /// <summary>What a ray hit gets a mark: a wall, an object, a body of the game's own with or without a mesh. Nothing and an area do not.</summary>
    [Test]
    public async Task ARayLeavesAMarkOnWhateverItHits()
    {
        Ground();
        var wall = new RuptureBuilding { Name = "Wall" };
        Part(wall, "Panel", new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 0.2f), "brick");
        Stand(wall);
        var column = Enter(Column(), new Vector3(6f, 0f, 0f));
        await UntilCut(column);
        AddChild(Own<StaticBody3D>("Crate", new Vector3(12f, 1f, 0f)));
        AddChild(new CsgBox3D { Position = new Vector3(18f, 1f, 0f), Size = Vector3.One * 2f, UseCollision = true });
        var area = new Area3D { Position = new Vector3(24f, 1f, 0f) };
        area.AddChild(new CollisionShape3D { Shape = new BoxShape3D() });
        AddChild(area);
        await Steps(3);
        int had = RuptureBulletMarks.Count;
        foreach (float x in new[] { 0f, 6f, 12f, 18f }) Check(RuptureBulletMarks.Leave(Shot(new Vector3(x, 1.4f, 6f), new Vector3(x, 1.4f, 0f))), $"one at {x} m");
        Check(!RuptureBulletMarks.Leave(Shot(new Vector3(0f, 9f, 6f), new Vector3(0f, 9f, 0f))), "a ray that hit nothing");
        var through = PhysicsRayQueryParameters3D.Create(new Vector3(24f, 1f, 6f), new Vector3(24f, 1f, 0f));
        through.CollideWithAreas = true;
        Check(!RuptureBulletMarks.Leave(GetWorld3D().DirectSpaceState.IntersectRay(through)), "an area is not solid");
        Check(RuptureBulletMarks.Count == had + 4, $"four in all: {RuptureBulletMarks.Count - had}");
        var bearers = RuptureMarks.Instance.Bearers.ToList();
        Check(bearers.Count == 3 && bearers.All(b => b.All.Single().corners.Length > 0), $"each lies on something: {bearers.Count}");
        RuptureBulletMarks.Clear();
        Check(RuptureBulletMarks.Count == 0, "all are gone");
    }

    /// <summary>A mark goes along with a body of the game's own that moves, and goes when that goes.</summary>
    [Test]
    public async Task AMarkGoesAlongWithTheBodyItIsOn()
    {
        var crate = Own<AnimatableBody3D>("Crate", new Vector3(0f, 1f, 0f));
        crate.SyncToPhysics = false;
        AddChild(crate);
        await Steps(3);
        Check(RuptureBulletMarks.Leave(Shot(new Vector3(0.3f, 1.2f, 6f), new Vector3(0.3f, 1.2f, 0f))), "it takes one");
        crate.Position += new Vector3(5f, 0f, 0f);
        crate.RotateY(Mathf.Pi / 2f);
        await Steps(3);
        var mark = RuptureMarks.Instance.Bearers.Single();
        var at = mark.Frame.MultiplyPoint3x4(mark.All.Single().corners[0].at).G;
        Check(at.DistanceTo(crate.ToGlobal(new Vector3(0.3f, 0.2f, 1f))) < 0.1f, $"it is on the same spot of it: {at}");
        crate.QueueFree();
        await Steps(3);
        Check(RuptureBulletMarks.Count == 0, "it went with it");
    }

    /// <summary>A striker as small as a bullet leaves a mark on what Rupture knows, a wall or a body that dents, unless it is told not to.</summary>
    [Test]
    public async Task ASmallStrikerLeavesAMark()
    {
        Ground();
        var wall = new RuptureBuilding { Name = "Wall" };
        Part(wall, "Panel", new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 0.3f), "brick");
        Stand(wall);
        var tank = Own<StaticBody3D>("Tank", new Vector3(6f, 1f, 0f));
        tank.AddChild(new RuptureDentable());
        AddChild(tank);
        AddChild(Own<StaticBody3D>("Block", new Vector3(12f, 1f, 0f)));
        await Steps(3);
        foreach (var (x, leaves, marks) in new[] { (0f, false, 0), (0f, true, 1), (6f, true, 2), (12f, true, 2) })
        {
            var bullet = new RigidBody3D { Mass = 0.01f, GravityScale = 0f, Position = new Vector3(x, 1f, 4f), LinearVelocity = new Vector3(0f, 0f, -60f), ContinuousCd = true };
            bullet.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.01f } });
            bullet.AddChild(new RuptureStriker { LeavesMarks = leaves });
            AddChild(bullet);
            await Steps(15);
            Check(RuptureBulletMarks.Count == marks, $"at {x} m, leaves marks {leaves}: {RuptureBulletMarks.Count}, not {marks}");
            bullet.Free();
        }
    }

    /// <summary>A shot takes out part of a pane that was baked in parts, and the rest stays in its frame, cracked. A bake keeps that.</summary>
    [Test]
    public async Task AShotTakesOutPartOfAPane()
    {
        Ground();
        var window = Stand(Window(20));
        await Steps(3);
        var live = window.Live;
        Check(live.structure.glassCarriesNothing, "it is kept with the bake that its glass carries nothing");
        int pane = System.Array.FindIndex(live.structure.elements, e => e.name == "Pane");
        var (first, end) = live.structure.PiecesOf(pane);
        Check(end - first >= 20, $"it is in parts: {end - first}");
        live.Break(new UnityEngine.Vector3(0.1f, 1.6f, 0f), 0.05f, UnityEngine.Vector3.forward * -6f);
        await Steps(20);
        int stand = 0;
        for (int i = first; i < end; i++) if (live.pieces.state[i] == Baked.PieceState.Standing) stand++;
        Check(stand > 0 && stand < end - first, $"part of it is out: {stand} of {end - first} stand");
        await Until(() => live.crackLook.Open > 0, "and what stands is cracked");
        var plain = Window(0);
        plain.BakeParts();
        Check(!plain.Structure.Read().glassCarriesNothing, "without the setting glass is as anything else");
        var light = new RuptureBuilding { Name = "Light" };
        Part(light, "Footing", new Vector3(0f, 0.25f, 0f), new Vector3(8f, 0.5f, 0.6f));
        Part(light, "Pane", new Vector3(-3f, 1.1f, 0f), new Vector3(1f, 1.2f, 0.02f), "glass");
        Part(light, "Mullion", new Vector3(-1f, 1.25f, 0f), new Vector3(0.12f, 1.5f, 0.12f));
        Part(light, "Board", new Vector3(3f, 1.25f, 0f), new Vector3(1f, 1.5f, 0.05f), "timber");
        light.BakeParts();
        var cut = light.Structure.Read();
        for (int i = 0; i < cut.elements.Length; i++)
            if (cut.elements[i].name != "Footing") Check(cut.PieceCountOf(i) == 1, $"the {cut.elements[i].name} weighs less than one piece, and is cut into {cut.PieceCountOf(i)}");
        light.Free();
        plain.Free();
    }

    /// <summary>No blow and no blast breaks an object of steel: it dents and stays in one piece. With blows_break_steel they do, and Break always does.</summary>
    [Test]
    public async Task NoBlowBreaksSteelUnlessItMay()
    {
        Ground();
        RuptureObject steel = Enter(Column("steel"), Vector3.Zero), may = Enter(Column("steel"), new Vector3(20f, 0f, 0f));
        may.Set("blows_break_steel", true);
        await UntilCut(steel);
        await UntilCut(may);
        float much = steel.BreakEnergy * 20f;
        foreach (var one in new[] { steel, may })
        {
            Vector3 at = one.GlobalPosition + new Vector3(0f, 1f, 0.2f);
            one.Strike(at, Vector3.Forward, much);
            one.ApplyDamage(much, at, Vector3.Forward);
            RuptureBuilding.Blast(at + Vector3.Back, much * 20f);
        }

        await Steps(30);
        Check(may.IsBroken, "with the setting on it breaks");
        Check(!steel.IsBroken, "without it nothing breaks it");
        steel.Break(steel.GlobalPosition + Vector3.Up);
        await Steps(5);
        Check(steel.IsBroken, "a script can");
    }

    /// <summary>A body of metal of the game's own dents where it is struck, in its own mesh, says so, and is straight again when it is put back.</summary>
    [Test]
    public async Task ADentableDentsTheGamesOwnMesh()
    {
        Ground();
        var tank = Own<StaticBody3D>("Tank", new Vector3(0f, 1f, 0f));
        var dentable = new RuptureDentable { Name = "Dentable" };
        tank.AddChild(dentable);
        AddChild(tank);
        var skin = tank.GetNode<MeshInstance3D>("Skin");
        var straight = skin.Mesh;
        int told = 0;
        dentable.Dented += _ => told++;
        await Steps(3);
        Check(ReferenceEquals(skin.Mesh, straight), "it is drawn as it was");
        Ball(new Vector3(0f, 1.2f, 4f), new Vector3(0f, 0f, -12f), 300f);
        await Steps(30);
        Check(dentable.Dents == 1 && told == 1, $"one blow, one dent: {dentable.Dents}, told {told}");
        Check(!ReferenceEquals(skin.Mesh, straight), "its node shows the dented mesh");
        float deepest = skin.Mesh.GetFaces().Where(p => p.Z > 0f && new Vector2(p.X, p.Y - 0.2f).Length() < 0.1f).Min(p => p.Z);
        Check(deepest is < 0.995f and > 0.5f, $"pushed in where the ball struck: {deepest}");
        Check(RuptureDentable.RestoreAll() == 1 && dentable.Dents == 0, "all are taken out");
        await Steps(3);
        Check(ReferenceEquals(skin.Mesh, straight), "and it has its own mesh again");
        Check(dentable.Dent(new Vector3(0.2f, 1f, 1f), new Vector3(0f, 0f, -1f), 20000f), "a blow of the game's own does it too");
        await Steps(3);
        dentable.Free();
        await Steps(3);
        Check(ReferenceEquals(skin.Mesh, straight), "without the node it is as it was");
    }

    /// <summary>The scene check knows what a dentable and the marks need.</summary>
    [Test]
    public static void CheckFindsWhatADentableLacks()
    {
        var bare = new StaticBody3D { Name = "Bare" };
        var under = new RuptureDentable { Name = "Under" };
        var loose = new RuptureDentable { Name = "Loose" };
        var second = new RuptureBulletMarks { Name = "Second" };
        bare.AddChild(under);
        var root = Level(bare, loose, new RuptureBulletMarks { Name = "First" });
        Finds(root, loose, true, "put it under the body");
        Finds(root, under, true, "nothing to dent");
        root.AddChild(second);
        Check(RuptureChecker.Check(root).Any(f => f.Message.Contains("Only one is used", System.StringComparison.Ordinal)), "one set of marks a scene");
        root.Free();
    }

    /// <summary>No setting has the name of one that the engine's own node has already: one of the two could then not be set.</summary>
    [Test]
    public static void SettingsHaveNamesOfTheirOwn()
    {
        var plain = new Node3D();
        var taken = new HashSet<string>();
        foreach (var one in plain.GetPropertyList()) taken.Add(one["name"].AsString());
        plain.Free();
        foreach (var kind in typeof(RuptureNode).Assembly.GetTypes())
        {
            if (kind.IsAbstract || !kind.IsSubclassOf(typeof(RuptureNode))) continue;
            var node = (RuptureNode)System.Activator.CreateInstance(kind);
            foreach (var one in node._GetPropertyList())
            {
                string name = one["name"].AsString();
                if (!((PropertyUsageFlags)one["usage"].AsInt32()).HasFlag(PropertyUsageFlags.Group)) Check(!taken.Contains(name), $"{kind.Name}: {name} is a setting of every Node3D");
            }

            node.Free();
        }
    }
}
