using System;
using System.Globalization;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// Single things to break: two columns, a vase, a pane of glass and a crate. Left mouse: fire a slug. S: run the saw through the columns.
/// B: break them all. R: put them back. Arrow keys: walk round.
/// <para>For the checks, after "--": --do slug|saw|all, --steps n, --shots folder.</para>
/// </summary>
public partial class ObjectsDemo : Node3D
{
    const float SawSpeed = 3f, SawEnd = 0f;

    RuptureSaw saw;
    Node3D blade;
    Camera3D eye;
    Label words;
    Vector3 home;
    string act = "", shots;
    int n, steps;
    float round = 0.18f;
    bool sawing;

    /// <inheritdoc />
    public override void _Ready()
    {
        var given = OS.GetCmdlineUserArgs();
        for (int i = 0; i + 1 < given.Length; i += 2)
        {
            if (given[i] == "--do") act = given[i + 1];
            if (given[i] == "--steps") steps = int.Parse(given[i + 1], CultureInfo.InvariantCulture);
            if (given[i] == "--shots") shots = given[i + 1];
        }

        saw = GetNode<RuptureSaw>("Saw");
        blade = saw.GetNode<Node3D>("Blade");
        home = saw.Position;
        eye = new Camera3D { Fov = 45f };
        words = new Label { Position = new Vector2(16f, 12f), Text = "Left mouse: fire   S: saw   B: break them all   R: put them back   Arrows: walk round   Esc: the list of demos" };
        AddChild(eye);
        AddChild(words);
        ProcessPriority = 2000;
    }

    void Fire(Vector3 from, Vector3 speed)
    {
        var slug = new RigidBody3D { Mass = 60f, Position = from, LinearVelocity = speed, Name = "Slug" };
        slug.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.12f } });
        slug.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.15f, 0.15f, 0.17f), Metallic = 0.8f, Roughness = 0.4f } });
        slug.AddChild(new RuptureStriker());
        AddChild(slug);
    }

    void BreakAll()
    {
        foreach (var child in GetChildren())
            if (child is RuptureObject one) one.Strike(one.GlobalPosition + Vector3.Up * 0.5f, Vector3.Forward * 4f, one.BreakEnergy);
    }

    void PutBack()
    {
        RuptureObject.RestoreAll();
        foreach (var child in GetChildren()) if (child is RigidBody3D) child.QueueFree();
        saw.Position = home;
        sawing = false;
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            var way = eye.ProjectRayNormal(GetViewport().GetMousePosition());
            Fire(eye.GlobalPosition + way * 2f, way * 45f);
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        DemoMenu.BackOn(key, this);
        if (key.Keycode == Key.S) { saw.Position = home; sawing = true; }
        if (key.Keycode == Key.B) BreakAll();
        if (key.Keycode == Key.R) PutBack();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        n++;
        if (n == 50 && act == "slug")
        {
            var targets = new[] { new Vector3(-4.6f, 1.3f, 0f), new Vector3(0.6f, 1.45f, 0f), new Vector3(3f, 1.6f, 0f), new Vector3(5.4f, 0.7f, 0f) };
            foreach (var at in targets) { var from = at + new Vector3(0.5f, 0.3f, 9f); Fire(from, (at - from).Normalized() * 45f); }
        }

        if (n == 50 && act == "saw") sawing = true;
        if (n == 50 && act == "all") BreakAll();
        if (sawing)
        {
            blade.RotateY((float)delta * 40f);
            saw.Position += Vector3.Right * (SawSpeed * (float)delta);
            if (saw.Position.X > SawEnd) { saw.Position = home; sawing = false; }
        }

        if (act.Length > 0 && n % 50 == 0) Say();
        if (steps > 0 && n >= steps) GetTree().Quit();
    }

    void Say()
    {
        var says = new System.Text.StringBuilder($"{n}:");
        foreach (var child in GetChildren())
            if (child is RuptureObject one) says.Append(CultureInfo.InvariantCulture, $" {one.Name} {one.Mass:F0} kg{(one.IsReady ? "" : " (being cut)")}{(one.IsBroken ? $" broken, {one.LoosePieces} loose" : "")};");
        GD.Print(says.ToString(), $" {RuptureLoop.Instance?.StepTime:F1} ms a step");
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (act.Length == 0) round += Input.GetAxis("ui_left", "ui_right") * (float)delta;
        eye.LookAtFromPosition(new Vector3(MathF.Sin(round) * 10.5f + 0.3f, 2.6f, MathF.Cos(round) * 10.5f), new Vector3(0.3f, 1.75f, 0f));
        if (shots == null || n == 0) return;
        words.Visible = false;
        RenderingServer.ForceDraw(false);
        GetViewport().GetTexture().GetImage().SaveJpg($"{shots}/f_{n:0000}.jpg", 0.92f);
    }
}
