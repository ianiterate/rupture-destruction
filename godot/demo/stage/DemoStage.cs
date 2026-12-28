using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// What every demo scene shares: a camera that circles the scene with the arrow keys, a box that lists the scene's keys, a slug
/// fired at the mouse, and R to load the scene again. Each scene's own script derives from it and says what its number keys do:
/// those few lines are the example to read.
/// </summary>
public abstract partial class DemoStage : Node3D
{
    const float TurnSpeed = 60f, TiltSpeed = 40f;       // degrees a second
    const double SlugLife = 8.0;                        // s

    Label box;
    PanelContainer panel;
    DemoTake take;
    double frame;

    /// <summary>The scene's name, shown above its keys.</summary>
    [Export] public string Title { get; set; } = "Rupture";

    /// <summary>The camera circles this point.</summary>
    [Export] public Vector3 LookAtPoint { get; set; } = new(0f, 2f, 0f);

    /// <summary>How far the camera stands from that point, m.</summary>
    [Export] public float Distance { get; set; } = 12f;

    /// <summary>The camera's angle round the point, degrees.</summary>
    [Export] public float Yaw { get; set; } = -35f;

    /// <summary>The camera's angle above the ground, degrees.</summary>
    [Export] public float Pitch { get; set; } = 14f;

    /// <summary>What a slug weighs, kg.</summary>
    [Export] public float SlugMass { get; set; } = 60f;

    /// <summary>How fast a slug goes, m/s.</summary>
    [Export] public float SlugSpeed { get; set; } = 120f;

    /// <summary>What a slug and a wrecking ball look like.</summary>
    protected static StandardMaterial3D Steel { get; } = new() { AlbedoColor = new Color(0.12f, 0.12f, 0.14f), Metallic = 0.8f, Roughness = 0.4f };

    /// <summary>The camera the scene is seen through.</summary>
    protected Camera3D View { get; private set; }

    /// <summary>The scene's keys, one to a line, as shown on screen.</summary>
    protected abstract string Keys { get; }

    /// <summary>A line under the keys that changes as the scene plays; empty for none.</summary>
    protected virtual string Status => "";

    /// <summary>Whether a click fires a slug in this scene.</summary>
    protected virtual bool ClickFires => true;

    /// <summary>Whether the mouse button is held down.</summary>
    protected static bool Held => Input.IsMouseButtonPressed(MouseButton.Left);

    /// <summary>A number key was pressed.</summary>
    /// <param name="key">Which: 1 to 5.</param>
    protected abstract void Act(int key);

    /// <summary>The scene's own tool is used at a point: what the number key for it does at the mouse. For a film, which has no mouse.</summary>
    /// <param name="point">Where, in the world.</param>
    protected virtual void Aim(Vector3 point) => FireAt(point);

    /// <summary>What <see cref="Aim"/> does, for a film.</summary>
    internal void Use(Vector3 at) => Aim(at);

    /// <summary>What a key does, for a film that presses them by itself.</summary>
    internal void Press(int key) => Act(key);

    /// <summary>Makes the camera and the box of keys. An override calls this first.</summary>
    public override void _Ready()
    {
        ProcessPriority = 2000;     // (drawn, and filmed, once everything has moved)
        View = new Camera3D { Fov = 45f, Far = 600f };
        AddChild(View);
        panel = new PanelContainer { Position = new Vector2(12f, 12f), CustomMinimumSize = new Vector2(400f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        box = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        panel.AddChild(box);
        AddChild(panel);
        take = DemoTake.Asked(this);
        if (take != null) panel.Visible = false;
        Orbit(0f);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (ClickFires && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) FireAt(UnderMouse());
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode is >= Key.Key1 and <= Key.Key5) Act((int)(key.Keycode - Key.Key0));
        if (key.Keycode == Key.R) GetTree().ReloadCurrentScene();
        if (key.Keycode == Key.H) panel.Visible = !panel.Visible;
        DemoMenu.BackOn(key, this);
    }

    /// <summary>Fires one slug from the camera at a point.</summary>
    /// <param name="target">The point, in the world.</param>
    /// <returns>The slug.</returns>
    public RigidBody3D FireAt(Vector3 target)
    {
        var way = (target - View.GlobalPosition).Normalized();
        var slug = Ball(View.GlobalPosition + way * 2f, 0.175f, SlugMass, Steel, SlugLife);
        slug.LinearVelocity = way * SlugSpeed;
        return slug;
    }

    /// <summary>A ball that breaks what it runs into.</summary>
    /// <param name="at">Where, in the world.</param>
    /// <param name="radius">m.</param>
    /// <param name="mass">kg.</param>
    /// <param name="look">What it looks like.</param>
    /// <param name="life">How long it stays, s.</param>
    /// <returns>It, at rest.</returns>
    protected RigidBody3D Ball(Vector3 at, float radius, float mass, Material look, double life)
    {
        var ball = new RigidBody3D { Name = "Ball", Mass = mass };
        ball.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = radius } });
        ball.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = radius, Height = 2f * radius }, MaterialOverride = look });
        ball.AddChild(new RuptureStriker());        // (what it strikes breaks before it arrives, then it meets the pieces)
        AddChild(ball);
        ball.GlobalPosition = at;
        GetTree().CreateTimer(life, false, true).Timeout += () => { if (IsInstanceValid(ball)) ball.QueueFree(); };
        return ball;
    }

    /// <summary>What the mouse points at, if anything.</summary>
    /// <param name="point">Where that is, in the world.</param>
    /// <param name="side">The way its surface faces there.</param>
    /// <param name="body">The body it is.</param>
    /// <returns>True if it points at something.</returns>
    protected bool UnderMouse(out Vector3 point, out Vector3 side, out Rid body)
    {
        var mouse = GetViewport().GetMousePosition();
        var from = View.ProjectRayOrigin(mouse);
        using var ask = PhysicsRayQueryParameters3D.Create(from, from + View.ProjectRayNormal(mouse) * 500f, uint.MaxValue);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ask);
        bool met = hit.Count > 0;
        (point, side, body) = met ? (hit["position"].AsVector3(), hit["normal"].AsVector3(), hit["rid"].AsRid()) : (LookAtPoint, Vector3.Up, default);
        return met;
    }

    /// <summary>The point of the scene under the mouse, or the point the camera circles if the mouse is over nothing.</summary>
    protected Vector3 UnderMouse()
    {
        UnderMouse(out var point, out _, out _);
        return point;
    }

    /// <summary>The way the camera looks.</summary>
    protected Vector3 Ahead => -View.GlobalBasis.Z;

    /// <summary>The scene's nodes of a kind, in the order they stand in it.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    protected IEnumerable<T> Things<T>() => GetChildren().OfType<T>();

    /// <summary>The scene's one node of a kind.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    protected T Thing<T>() => Things<T>().First();

    /// <summary>The middle of a thing, in the world.</summary>
    /// <param name="thing">A node with one mesh somewhere under it.</param>
    protected static Vector3 MiddleOf(Node3D thing)
    {
        var mesh = (MeshInstance3D)thing.FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        return mesh.GlobalTransform * mesh.GetAabb().GetCenter();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) => take?.Step();

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        Orbit((float)delta);
        frame = frame <= 0.0 ? delta : Mathf.Lerp(frame, delta, 0.05);
        string status = Status;
        if (panel.Visible) box.Text = $"{Title}\n{Keys}\nR  Load the scene again\nArrows  Turn the camera\nH  Hide these keys\nEsc  Back to the list of demos{(status.Length > 0 ? "\n\n" + status : "")}\n{frame * 1000.0:0.0} ms a frame";
        take?.Drawn(status);
    }

    void Orbit(float time)
    {
        if (take == null)
        {
            Yaw += Input.GetAxis("ui_left", "ui_right") * TurnSpeed * time;
            Pitch = Math.Clamp(Pitch + Input.GetAxis("ui_down", "ui_up") * TiltSpeed * time, 2f, 70f);
        }

        var (sin, cos) = MathF.SinCos(Mathf.DegToRad(Yaw));
        var (up, flat) = MathF.SinCos(Mathf.DegToRad(Pitch));
        View.LookAtFromPosition(LookAtPoint + new Vector3(sin * flat, up, cos * flat) * Distance, LookAtPoint);
    }
}
