using System;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <summary>The tests, and what they build with.</summary>
public partial class Suite : Node3D
{
    static readonly StandardMaterial3D grey = new() { AlbedoColor = new Color(0.7f, 0.7f, 0.7f) };

    /// <summary>The folder for the files of this run. (Of its own: every copy of this project has the same user folder, and two may be tested at once.)</summary>
    internal static string OwnFolder => OS.GetUserDataDir().PathJoin($"tests-{OS.GetProcessId()}");

    static string OwnFile(string name)
    {
        DirAccess.MakeDirRecursiveAbsolute(OwnFolder);
        return OwnFolder.PathJoin(name);
    }

    static void Check(bool so, string what) { if (!so) throw new UnmetException(what); }

    async Task Steps(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    void Ground()
    {
        var ground = new StaticBody3D { Position = new Vector3(0f, -0.5f, 0f) };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(200f, 1f, 200f) } });
        AddChild(ground);
    }

    static void Part(Node3D of, string name, Vector3 at, Vector3 size, string matter = null)
    {
        var part = new MeshInstance3D { Name = name, Mesh = new Godot.BoxMesh { Size = size }, Position = at, MaterialOverride = grey };
        if (matter != null) part.AddChild(new RuptureElement { Matter = RuptureMatter.Preset(matter) });
        of.AddChild(part);
    }

    // Four columns and a slab on each floor, the size of a garage.
    static RuptureBuilding Frame(int floors = 2, string columns = null)
    {
        var made = new RuptureBuilding { Name = "Frame" };
        for (int f = 0; f < floors; f++)
        {
            for (int c = 0; c < 4; c++) Part(made, $"Column{f}{c}", new Vector3(c % 2 * 4f - 2f, f * 3.2f + 1.5f, c / 2 * 4f - 2f), new Vector3(0.3f, 3f, 0.3f), columns);
            Part(made, $"Slab{f}", new Vector3(0f, f * 3.2f + 3.1f, 0f), new Vector3(4.6f, 0.2f, 4.6f));
        }
        return made;
    }

    // Only baked, never in a scene.
    static RuptureStructure Bake(RuptureBuilding building)
    {
        var baked = building.BakeParts();
        building.Free();
        return baked;
    }

    RuptureBuilding Stand(RuptureBuilding building)
    {
        if (building.Structure == null) building.BakeParts();
        AddChild(building);
        return building;
    }

    RigidBody3D Ball(Vector3 at, Vector3 speed, float mass = 3000f, bool strikes = true)
    {
        var ball = new RigidBody3D { Mass = mass, Position = at, LinearVelocity = speed };
        ball.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.6f } });
        if (strikes) ball.AddChild(new RuptureStriker());
        AddChild(ball);
        return ball;
    }

    static float CutColumns(RuptureBuilding of) => of.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1.5f, 0f)), new Vector3(6f, 0.8f, 6f));

    /// <summary>A baked frame weighs what its parts weigh.</summary>
    [Test]
    public static void BakeWeighsWhatThePartsWeigh()
    {
        var baked = Bake(Frame()).Read();
        float slab = 4.6f * 4.6f * 0.2f, column = 0.3f * 0.3f * 3f, asked = (slab * 2 + column * 8) * 2400f;
        Check(baked.elements.Length == 10, $"10 parts, not {baked.elements.Length}");
        Check(baked.pieceCount > 30, $"cut into pieces: {baked.pieceCount}");
        Check(Mathf.Abs(baked.totalMass - asked) < asked * 0.02f, $"{asked:F0} kg asked, {baked.totalMass:F0} made");
    }

    /// <summary>Two parts of one size, one of concrete and one of timber, are each cut and drawn as what they are.</summary>
    [Test]
    public static void PartsOfOneSizeKeepTheirOwnMatter()
    {
        var building = new RuptureBuilding { Name = "Pair" };
        var looks = new[] { new StandardMaterial3D(), new StandardMaterial3D() };
        for (int i = 0; i < 2; i++)
        {
            var part = new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.3f, 3f, 0.3f), Material = looks[i] }, Position = new Vector3(3f * i, 1.5f, 0f) };
            building.AddChild(part);
            if (i == 1) part.AddChild(new RuptureElement { Matter = RuptureMatter.Preset("timber") });
        }

        var baked = Bake(building).Read();
        Check(baked.shapes.Length == 2 && baked.materials.Length >= 2, $"two kinds: {baked.shapes.Length} shapes, {baked.materials.Length} looks");
        float wanted = 0.27f * (RuptureMatter.Preset("concrete").Numbers.density + RuptureMatter.Preset("timber").Numbers.density);
        Check(Mathf.Abs(baked.totalMass - wanted) < wanted * 0.02f, $"one of them is lighter: {baked.totalMass} kg, {wanted} wanted");
    }

    /// <summary>Parts that look alike are cut once, whether they have one mesh or each their own; one whose texture lies otherwise is not.</summary>
    [Test]
    public static void PartsThatAreAlikeAreCutOnce()
    {
        var building = new RuptureBuilding { Name = "Row" };
        var look = new StandardMaterial3D { Uv1Scale = Vector3.One * 0.5f };        // (a picture of 2 m)
        foreach (float x in new[] { 0f, 4f, 8f, 11f }) building.AddChild(new MeshInstance3D { Position = new Vector3(x, 1.5f, 0f), Mesh = new Samples.RealBox { Size = new Vector3(0.4f, 3f, 0.4f), From = new Vector3(x, 1.5f, 0f), Material = look } });
        var baked = Bake(building).Read();
        Check(baked.elements.Length == 4 && baked.shapes.Length == 2, $"four posts, two of a kind and one apart: {baked.elements.Length} parts of {baked.shapes.Length} shapes");
    }

    /// <summary>The triangles that are drawn face outwards.</summary>
    [Test]
    public static void WhatIsDrawnFacesOutwards()
    {
        var baked = Bake(Frame(1)).Read();
        foreach (var shape in baked.shapes)
        {
            var arrays = shape.whole.Of(0).SurfaceGetArrays(0);
            var p = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var n = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(); var t = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            var middle = shape.bounds.center.G;
            for (int i = 0; i < t.Length; i += 3)
            {
                // (Godot's front is the side from which the corners go round clockwise.)
                var front = (p[t[i + 2]] - p[t[i]]).Cross(p[t[i + 1]] - p[t[i]]);
                Check(front.Dot(n[t[i]]) > 0f, "a triangle is seen from behind");
                Check(front.Dot(p[t[i]] - middle) > 0f, "a side of a box faces inwards");
            }
        }
    }

    /// <summary>A baked building is the same after it was saved and loaded.</summary>
    [Test]
    public static void SavedAndLoadedItIsTheSame()
    {
        var made = Bake(Frame(2, "steel"));
        string at = OwnFile("rupture_test.res");
        Check(ResourceSaver.Save(made, at) == Error.Ok, "it is saved");
        var back = ResourceLoader.Load<RuptureStructure>(at, null, ResourceLoader.CacheMode.Ignore);
        var a = made.Read(); var b = back.Read();
        Check(a.pieceCount == b.pieceCount && a.elements.Length == b.elements.Length && a.links.Length == b.links.Length, "as many pieces, parts and joints");
        Check(Mathf.Abs(a.totalMass - b.totalMass) < 0.01f, "as heavy");
        Check(back.Matter.Length == 2 && Array.Exists(back.Matter, m => m.Numbers.density > 7000f), "steel is still steel");
        DirAccess.RemoveAbsolute(at);
    }

    /// <summary>Left alone it stands, and nothing comes off it.</summary>
    [Test]
    public async Task LeftAloneItStands()
    {
        Ground();
        var frame = Stand(Frame(3));
        await Steps(150);
        Check(frame.StandingShare > 0.9999f, $"all of it stands: {frame.StandingShare}");
    }

    /// <summary>With its columns cut it comes down, and Restore puts all of it back.</summary>
    [Test]
    public async Task WithoutColumnsItComesDownAndIsPutBack()
    {
        Ground();
        var frame = Stand(Frame());
        int came = 0;
        frame.Broke += (count, _) => came += count;
        await Steps(5);
        Check(CutColumns(frame) > 300f, "the cut takes something away");
        await Steps(150);
        Check(frame.StandingShare < 0.2f, $"hardly anything stands: {frame.StandingShare}");
        Check(came > 0, "it says that pieces came loose");
        float height = Highest(frame);
        Check(height < 5.5f, $"what is loose lies lower than it stood: {height}");
        Check(frame.Restore(), "there is something to put back");
        await Steps(30);
        Check(frame.StandingShare > 0.9999f, "all of it stands again");
    }

    static float Highest(RuptureBuilding of)
    {
        float top = 0f;
        foreach (var body in of.Live.bodies.all) if (body.active) top = Mathf.Max(top, body.Centre.y);
        return top;
    }

    /// <summary>What settled becomes ground: fewer bodies, and a ball that is dropped there lies on it.</summary>
    [Test]
    public async Task SettledRubbleBecomesGround()
    {
        Ground();
        var frame = Stand(Frame(1));
        frame.Set("merge_settled_after", 0.3f); frame.Set("merge_below_mass", 1e6f); frame.Set("merge_batch", 1);
        await Steps(5);
        CutColumns(frame);
        await Steps(500);
        Check(RubbleField.Triangles > 0, "there is rubble");
        int left = 0;
        foreach (var body in frame.Live.bodies.all) if (body.active) left++;
        Check(left == 0, $"no loose bodies are left: {left}");
        foreach (var (x, z) in new[] { (0f, 0f), (1.4f, 1.4f), (-1.4f, 1f), (1f, -1.4f) })
        {
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 5f, z), new Vector3(x, -1f, z)));
            Check(hit.Count > 0 && hit["position"].AsVector3().Y is > 0.4f and < 2.6f, $"the slab is solid at {x}, {z}: {(hit.Count > 0 ? hit["position"].AsVector3().Y : -9f)}");
        }
        var ball = Ball(new Vector3(0f, 6f, 0f), Vector3.Zero, 20f, false);
        await Steps(150);
        Check(ball.Position.Y > 0.65f, $"it lies on the slab, not in it: {ball.Position.Y}");
        RuptureBuilding.RestoreAll();
        Check(RubbleField.Triangles == 0, "put back, there is none");
    }

    /// <summary>Rubble that became ground is solid where it lies, and not in between.</summary>
    [Test]
    public async Task RubbleIsSolidWhereItLies()
    {
        Ground();
        RuptureLoop.Need(this);
        var field = RubbleField.Instance;
        var batch = field.Begin(new UnityEngine.Vector3(5f, 0f, 5f));
        batch.AddBox(new UnityEngine.Vector3(3f, 0.5f, 5f), UnityEngine.Quaternion.identity, UnityEngine.Vector3.one, 0);
        batch.AddBox(new UnityEngine.Vector3(7f, 0.5f, 5f), UnityEngine.Quaternion.identity, UnityEngine.Vector3.one, 0);
        bool there = false;
        field.Commit(batch, () => there = true);
        // (It is made beside the game, on another thread, and a run without a window does not wait for that.)
        for (var clock = System.Diagnostics.Stopwatch.StartNew(); clock.ElapsedMilliseconds < 5000 && !there;) await Steps(1);
        await Steps(2);
        Check(there, "it says that it is in place");
        float Top(float x)
        {
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 5f, 5f), new Vector3(x, -1f, 5f)));
            return hit.Count > 0 ? hit["position"].AsVector3().Y : -9f;
        }
        Check(Mathf.Abs(Top(3f) - 1f) < 0.01f && Mathf.Abs(Top(7f) - 1f) < 0.01f, $"on the boxes: {Top(3f)}, {Top(7f)}");
        Check(Mathf.Abs(Top(5f)) < 0.01f, $"between them there is only ground: {Top(5f)}");
        Check(Mathf.Abs(UnityEngine.GroundRay.Under(new UnityEngine.Vector3(3f, 5f, 5f), 10f) - 1f) < 0.01f, "debris lands on it");
    }

    /// <summary>Out of the scene it leaves nothing behind: a second one leaves as much as the first (debris keeps one draw for each material).</summary>
    [Test]
    public async Task GoneItLeavesNothing()
    {
        await ComeAndGo();
        int bodies = UnityEngine.Host.all.Count, draws = Draws();
        await ComeAndGo();
        Check(UnityEngine.Host.all.Count <= bodies, $"{UnityEngine.Host.all.Count - bodies} bodies are left");
        Check(Draws() <= draws, $"{Draws() - draws} draws are left");
    }

    async Task ComeAndGo()
    {
        var frame = Frame();
        frame.Set("merge_draws", false);        // (each shape in a draw of its own)
        Stand(frame);
        await Steps(5);
        CutColumns(frame);
        await Steps(40);
        frame.Free();
        await Steps(3);
    }

    // (After the clean-up of what nobody holds any more.)
    static int Draws()
    {
#pragma warning disable S1215 // On purpose: it is asked whether what nobody holds any more is let go of.
        for (int i = 0; i < 2; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
#pragma warning restore S1215
        UnityEngine.Many.FreeDropped();
        return UnityEngine.Many.all.Count;
    }

    /// <summary>Every setting says what it does, takes a value and goes back to its default.</summary>
    [Test]
    public static void EverySettingIsExplained()
    {
        var frame = Frame(1);
        int n = 0;
        foreach (var one in frame._GetPropertyList())
        {
            if (((PropertyUsageFlags)one["usage"].AsInt32()).HasFlag(PropertyUsageFlags.Group)) continue;
            string name = one["name"].AsString();
            n++;
            Check(!string.IsNullOrEmpty(frame.Describe(name)), $"{name} has no tooltip");
            Check(frame._PropertyCanRevert(name) && frame.Get(name).Equals(frame._PropertyGetRevert(name)), $"{name} is not at its default");
        }
        Check(n > 20, $"they are all there: {n}");
        frame.Set("ragged_break", 0.25f);
        Check(Mathf.IsEqualApprox(frame.Get("ragged_break").AsSingle(), 0.25f), "it takes a value");
        frame.Free();
    }

    /// <summary>In slow motion a collapse goes on as it was, only slower, and stands still with the game.</summary>
    [Test]
    public async Task SlowMotionSlowsTheCollapse()
    {
        Ground();
        var tower = Stand(Frame(3));
        await Steps(5);
        try
        {
            tower.Collapse();
            await Steps(20);
            float before = UnityEngine.Time.time;
            Engine.TimeScale = 0.25;
            await Steps(8);
            Near(UnityEngine.Time.time - before, 8f * 0.25f / Engine.PhysicsTicksPerSecond, "the time goes on from where it was");
            Engine.TimeScale = 0.0;
            await Steps(2);
            float places = Places(tower);
            before = UnityEngine.Time.time;
            await Steps(10);
            Check(Mathf.Abs(UnityEngine.Time.time - before) <= 0f && Mathf.Abs(Places(tower) - places) <= 0f, $"all stands still: {UnityEngine.Time.time - before} s, {Places(tower) - places} m");
        }
        finally { Engine.TimeScale = 1.0; }

        await Steps(200);
        Check(tower.StandingShare < 0.5f, $"and goes on: {tower.StandingShare} stands");
    }

    // Where all that is loose is, as one number.
    static float Places(RuptureBuilding of)
    {
        float sum = 0f;
        foreach (var body in of.Live.bodies.all) if (body.active) sum += body.Centre.x + body.Centre.y + body.Centre.z;
        return sum;
    }
}
