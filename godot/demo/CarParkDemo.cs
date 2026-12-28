using System;
using System.Globalization;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// An open frame that shows what each of its parts carries: green what it was made for, red at its limit. Left mouse: take away what is
/// there, and see where its load goes. L: the colours on and off. R: put it back. Arrow keys: walk round.
/// <para>For the checks, after "--": --do columns, --steps n, --shots folder.</para>
/// </summary>
public partial class CarParkDemo : Node3D
{
    const float Bite = 0.45f;       // how much a click takes away, m

    RuptureBuilding frame;
    Camera3D eye;
    Label words;
    string act = "", shots;
    int n, steps;
    float round = 0.45f;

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

        frame = GetNode<RuptureBuilding>("Frame");
        eye = new Camera3D { Fov = 45f };
        words = new Label { Position = new Vector2(16f, 12f), Text = "Left mouse: take a part away   L: colours   R: put it back   Arrows: walk round   Esc: the list of demos" };
        AddChild(eye);
        AddChild(words);
        ProcessPriority = 2000;
    }

    // Takes a column out from its foot to its head: a few bites above one another.
    void TakeColumn(float x, float z)
    {
        for (float y = 0.75f; y < 2.6f; y += Bite) frame.Remove(new Vector3(x, y, z), Bite);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            var mouse = GetViewport().GetMousePosition();
            var from = eye.ProjectRayOrigin(mouse);
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + eye.ProjectRayNormal(mouse) * 200f));
            if (hit.Count > 0) frame.Remove(hit["position"].AsVector3(), Bite);
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        DemoMenu.BackOn(key, this);
        if (key.Keycode == Key.L) frame.ShowLoads = !frame.ShowLoads;
        if (key.Keycode == Key.R) RuptureBuilding.RestoreAll();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        n++;
        if (act == "columns" && n is 60 or 130 or 200) TakeColumn((n - 60) / 70 * 5f - 7.5f, 5f);
        if (act.Length > 0 && n % 25 == 0) GD.Print($"{n}: {frame.Live.Census()}");
        if (steps > 0 && n >= steps) GetTree().Quit();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (act.Length == 0) round += Input.GetAxis("ui_left", "ui_right") * (float)delta;
        eye.LookAtFromPosition(new Vector3(MathF.Sin(round) * -27f, 9f, MathF.Cos(round) * 27f), new Vector3(0f, 4f, 0f));
        if (shots == null || n == 0) return;
        words.Visible = false;
        RenderingServer.ForceDraw(false);
        GetViewport().GetTexture().GetImage().SaveJpg($"{shots}/f_{n:0000}.jpg", 0.92f);
    }
}
