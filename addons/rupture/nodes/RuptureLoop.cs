using System.Diagnostics;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Runs Rupture: gives all of it its turn in every physics step and every frame. It is made by itself with the first building
/// or striker, under the root of the scene tree, and goes on from scene to scene.
/// </summary>
public partial class RuptureLoop : Node
{
    /// <summary>In a physics step, before Rupture's turn: what the game moved is in its place by then.</summary>
    internal const int BeforeItsStep = ItsStep - 1;

    /// <summary>In a frame, after Rupture's turn: where that left everything.</summary>
    internal const int AfterItsFrame = ItsFrame + 1;

    const int ItsStep = -1000, ItsFrame = 1000;     // (first of all in a step, last of all in a frame)

    static RuptureLoop one;
    SceneTree tree;     // whose new nodes it is told of
    World3D world;
    long begun, stepped;

    /// <summary>What Rupture's own code took of the last physics step, ms.</summary>
    public double StepTime { get; private set; }

    /// <summary>What the physics engine took of the last step, ms.</summary>
    public double PhysicsTime { get; private set; }

    /// <summary>What Rupture's own code took of the last frame outside the physics step (drawing what is loose, mostly), ms.</summary>
    public double FrameTime { get; private set; }

    /// <summary>The one there is, or null before the first building or striker entered the scene.</summary>
    public static RuptureLoop Instance => one;

    /// <summary>Sees to it that there is one, in the world a node is in.</summary>
    /// <param name="near">A node in the scene.</param>
    internal static void Need(Node near)
    {
        if (IsInstanceValid(one)) { one.Enter(near.GetViewport().FindWorld3D()); return; }
        one = new RuptureLoop { Name = "RuptureLoop", ProcessPhysicsPriority = ItsStep, ProcessPriority = ItsFrame };
        one.Enter(near.GetViewport().FindWorld3D());
        Stage.Nodes = one;
        Hulls.Open();
        PlayTalk.Begin();
        MarkedMesh.Seeking = TheirMeshes.At;
        var tree = one.tree = near.GetTree();
        tree.NodeAdded += Adopted.Entered;
        tree.NodeAdded += Sun.Entered;
        Look(tree.Root);
        Callable.From(ComeIn).CallDeferred();
    }

    // At the end of the frame: until then the root is busy with the scene that comes in. (The one that asked for it may be gone by now, and it with it.)
    static void ComeIn()
    {
        if (IsInstanceValid(one) && one.GetParent() is null) one.tree.Root.AddChild(one);
    }

    static void Look(Node from)
    {
        Adopted.Entered(from);
        Sun.Entered(from);
        foreach (var child in from.GetChildren()) Look(child);
    }

    void Enter(World3D its)
    {
        if (its == world) return;
        world = its;
        Physics.space = its.Space;
        Physics.Direct = its.DirectSpaceState;
        Stage.Scenario = its.Scenario;
        UnityEngine.Time.fixedDeltaTime = (float)(Godot.Engine.TimeScale > 0.0 ? Godot.Engine.TimeScale : 1.0) / Godot.Engine.PhysicsTicksPerSecond;
    }

    // Everything goes into a new world, for the round that begins with this step.
    void Renew(RuptureRepeat keeper)
    {
        Physics.SyncTransforms();
        var (now, before) = FreshWorld.For(keeper);
        Enter(now);
        Host.MoveTo(now.Space);
        FreshWorld.Rest(before, now);
        keeper.Tell();
    }

    // First what the physics just did is told, then every script has its step. The physics runs when this returns.
    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (!UnityEngine.Time.Step(delta)) return;
        begun = Stopwatch.GetTimestamp();
        Between.Step();
        Physics.Direct = world.DirectSpaceState;
        Loop.Stepped();
        Adopted.Follow();
        using (RupturePerf.Measure("Contacts.Tell")) Contacts.Tell();
        Triggers.Tell();
        UnityEngine.Time.Pass(delta);
        Loop.Begin();
        if (RuptureWorld.Begin() is { } keeper) Renew(keeper);
        using (RupturePerf.Measure("Scripts.Step")) Loop.Each(k => k.step);
        Physics.SyncTransforms();
        stepped = Stopwatch.GetTimestamp();
        StepTime = Stopwatch.GetElapsedTime(begun, stepped).TotalMilliseconds;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        long from = Stopwatch.GetTimestamp();
        if (stepped != 0) PhysicsTime = Stopwatch.GetElapsedTime(stepped, from).TotalMilliseconds;
        stepped = 0;
        Physics.Direct = world.DirectSpaceState;
        Stage.Eye = GetViewport().GetCamera3D();
        UnityEngine.Time.Frame((float)delta);
        Loop.Stepped();
        Loop.Begin();
        Loop.Each(k => k.update);
        Loop.GoOn();
        Between.Lay();
        Loop.Each(k => k.late);
        using (RupturePerf.Measure("Drawing.Follow")) MeshRenderer.FollowAll();
        Between.Back();
        Drawn.EndFrame();
        Many.FreeDropped();
        Hulls.Begin();
        Kept.Frame(Godot.Time.GetTicksMsec());
        FrameTime = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    }

    /// <inheritdoc />
    public override void _ExitTree() => End();

    // (It comes into the scene at the end of the frame it is made in. If it goes before that, it leaves nothing behind either.)
    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what == NotificationPredelete) End();
    }

    void End()
    {
        // (One that is freed while it is in the scene hears both: that it goes, and then that it leaves the scene.)
        if (!ReferenceEquals(one, this)) return;
        tree.NodeAdded -= Adopted.Entered;
        tree.NodeAdded -= Sun.Entered;
        foreach (var left in Loop.all.ToArray()) if (left) UnityEngine.Object.Destroy(left.gameObject);
        Adopted.Forget();
        Between.Forget();
        Layers.Forget();
        Many.FreeAll();
        Drawn.Free();
        Host.FreeAll();
        PhysicsScene.FreeAll();
        Sun.Forget();
        MarkDrawing.Forget();
        HeatGlow.Forget();
        DustLook.Forget();
        Looks.Forget();
        Kept.Forget();
        Stage.Nodes = null;
        one = null;
    }
}
