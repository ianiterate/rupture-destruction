using System;
using System.Globalization;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// A house to knock about. Left mouse: throw a steel ball. Right mouse, held: a flame. B: a blast where you point. C: cut the
/// ground floor's columns. T: play back what happened, G: backwards. R: put it back. Arrow keys: walk round it.
/// L: from now on it breaks from large to small, or not.
/// <para>For the checks, after "--": --do ball|cut|floor|heat|replay|rubble|blast, --large 1, --steps n, --shots folder.</para>
/// </summary>
public partial class HouseDemo : Node3D
{
    static readonly StringName LargeToSmall = "large_to_small";
    RuptureBuilding house;
    RuptureReplay replay;
    RuptureFlame flame;
    Camera3D eye;
    Label words;
    string act = "", shots;
    int n, steps;
    bool large;
    float round = 0.7f;

    /// <inheritdoc />
    public override void _Ready()
    {
        var given = OS.GetCmdlineUserArgs();
        for (int i = 0; i + 1 < given.Length; i += 2)
        {
            if (given[i] == "--do") act = given[i + 1];
            if (given[i] == "--steps") steps = int.Parse(given[i + 1], CultureInfo.InvariantCulture);
            if (given[i] == "--shots") shots = given[i + 1];
            if (given[i] == "--large") large = given[i + 1] == "1";
        }
        house = GetNode<RuptureBuilding>("House");
        house.Set(LargeToSmall, large);
        replay = new RuptureReplay { Name = "Replay" };
        flame = new RuptureFlame { Name = "Flame", Enabled = false };
        eye = new Camera3D { Fov = 55f };
        words = new Label { Position = new Vector2(16f, 12f) };
        ShowKeys();
        foreach (var one in new Node[] { replay, flame, eye, words }) AddChild(one);
        ProcessPriority = 2000;
        replay.Record();
    }

    void Throw(Vector3 from, Vector3 speed)
    {
        var ball = new RigidBody3D { Mass = 6000f, Position = from, LinearVelocity = speed, Name = "Ball" };
        ball.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 1f } });
        ball.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 1f, Height = 2f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.15f, 0.15f, 0.17f), Metallic = 0.8f, Roughness = 0.4f } });
        ball.AddChild(new RuptureStriker());
        AddChild(ball);
    }

    float Cut() => house.RemoveBox(new Transform3D(Basis.Identity, house.GlobalPosition + new Vector3(0f, 1.2f, 3f)), new Vector3(14f, 0.8f, 7f)) / 1000f;

    // Where the mouse points, and the way there.
    bool Pointed(out Vector3 at, out Vector3 way)
    {
        var mouse = GetViewport().GetMousePosition();
        var from = eye.ProjectRayOrigin(mouse);
        way = eye.ProjectRayNormal(mouse);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + way * 200f));
        at = hit.Count > 0 ? hit["position"].AsVector3() : from + way * 40f;
        return hit.Count > 0;
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { Pointed(out _, out var way); Throw(eye.GlobalPosition + way * 3f, way * 30f); }
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        DemoMenu.BackOn(key, this);
        if (key.Keycode == Key.B && Pointed(out var at, out _)) RuptureBuilding.Blast(at, 4e6f);
        if (key.Keycode == Key.C) Cut();
        if (key.Keycode == Key.T) replay.Play();
        if (key.Keycode == Key.G) replay.Rewind(2f);
        if (key.Keycode == Key.R) PutBack();
        if (key.Keycode == Key.L) { large = !large; house.Set(LargeToSmall, large); PutBack(); ShowKeys(); }
    }

    void ShowKeys() => words.Text = "Left mouse: ball   Right mouse: flame   B: blast   C: cut the columns   T: replay   G: backwards   R: put it back   " +
                               $"L: from large to small ({(large ? "on" : "off")})   Arrows: walk round   Esc: the list of demos";

    void PutBack()
    {
        replay.Forget();
        RuptureBuilding.RestoreAll();
        foreach (var child in GetChildren()) if (child is RigidBody3D) child.QueueFree();
        replay.Record();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        n++;
        if (act.Length > 0) { Act(); return; }
        flame.Enabled = Input.IsMouseButtonPressed(MouseButton.Right);
        if (flame.Enabled && Pointed(out var at, out _)) flame.GlobalPosition = at;
    }

    void Act()
    {
        if (act == "ball" && n == 10) Throw(new Vector3(-4f, 2.5f, 24f), new Vector3(0f, 3f, -22f));
        if (act is "cut" or "replay" or "rubble" && n == 10) GD.Print($"cut {Cut():F1} t");
        if (act == "floor" && n == 10) GD.Print($"cut {house.RemoveBox(new Transform3D(Basis.Identity, new Vector3(0f, 1.6f, 0f)), new Vector3(16f, 2.4f, 12f)) / 1000f:F1} t");
        if (act == "blast" && n == 10) GD.Print($"blast {RuptureBuilding.Blast(new Vector3(-6f, 1.5f, 5f), 8e6f) / 1000f:F1} t");
        if (act == "heat" && n == 10) { flame.GlobalPosition = new Vector3(-6f, 1.6f, 4f); flame.Set("temperature", 1300f); flame.Set("radius", 2.5f); flame.Set("speed", 6f); flame.Enabled = true; }
        if (act == "replay" && n == 300) { replay.Stop(); GD.Print($"recorded {replay.Duration:F1} s"); replay.Rewind(2f); }
        if (act == "replay" && n == 480) replay.Play();
        if (n % 50 == 0) Say();
        if (steps > 0 && n >= steps) GetTree().Quit();
    }

    void Say()
    {
        string tape = replay.IsRecording ? "records" : "";
        if (replay.IsPlaying) tape = $"plays at {replay.Moment:F1} s";
        GD.Print($"{n}: {house.Live.Census()}; rubble {RubbleField.Triangles} triangles in {RubbleField.Renderers}; {tape}{(flame.Heating ? " heats" : "")}");
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (act.Length == 0) round += (Input.GetAxis("ui_left", "ui_right")) * (float)delta;
        eye.LookAtFromPosition(new Vector3(-MathF.Sin(round) * 25f, 7f, MathF.Cos(round) * 25f), new Vector3(0f, 5.8f, 0f));
        if (shots == null || n == 0) return;
        words.Visible = false;
        RenderingServer.ForceDraw(false);
        GetViewport().GetTexture().GetImage().SaveJpg($"{shots}/f_{n:0000}.jpg", 0.92f);
    }
}
