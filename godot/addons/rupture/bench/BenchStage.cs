using System;
using Godot;

namespace Rupture.Bench;

/// <summary>The benchmark's own stage: a floor, a light, a camera and the words on the screen. It is taken away when it is disposed.</summary>
sealed class BenchStage : IDisposable
{
    const float Wide = 400f;        // the floor, m

    readonly Node3D stage = new() { Name = "Stage" };
    readonly Node host;
    readonly Label words = new() { Position = new Vector2(16f, 16f), Visible = false };
    readonly Camera3D eye = new() { Name = "View", Far = 600f, Fov = 60f }, before;

    /// <summary>Initializes a new instance of the <see cref="BenchStage"/> class, and sets it up.</summary>
    /// <param name="host">What it is put under.</param>
    /// <param name="shadows">Whether its light casts shadows.</param>
    internal BenchStage(Node host, bool shadows)
    {
        this.host = host;
        before = host.GetViewport().GetCamera3D();
        stage.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Aces,
            },
        });
        stage.AddChild(new DirectionalLight3D { Name = "Sun", ShadowEnabled = shadows, RotationDegrees = new Vector3(-50f, 150f, 0f), DirectionalShadowMaxDistance = 140f });
        var floor = new StaticBody3D { Name = "Floor", Position = Vector3.Down * 0.5f };
        var size = new Vector3(Wide, 1f, Wide);
        floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        floor.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size, Material = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.45f, 0.43f) } } });
        stage.AddChild(floor);
        stage.AddChild(eye);
        // (New physics for every run: what lay in it before lets things come down another way.)
        if (!RuptureWorld.Repeats) stage.AddChild(new RuptureRepeat { Name = "Repeat" });
        var over = new CanvasLayer { Name = "Words", Layer = 100 };
        over.AddChild(words);
        words.AddThemeColorOverride("font_shadow_color", Colors.Black);
        stage.AddChild(over);
        host.AddChild(stage);
        eye.MakeCurrent();
    }

    /// <summary>What the copies are put under.</summary>
    internal Node3D Row { get; private set; }

    /// <summary>Makes room for the next run.</summary>
    internal void Begin()
    {
        Clear();
        Row = new Node3D { Name = "Row" };
        stage.AddChild(Row);
    }

    /// <summary>Takes away what stood there.</summary>
    internal void Clear()
    {
        Row?.Free();
        Row = null;
        RubbleField.Clear();
        RuptureDebris.Clear();
    }

    /// <summary>Places the camera.</summary>
    /// <param name="from">Where, from the middle of the stage.</param>
    /// <param name="at">What it looks at.</param>
    internal void Look(Vector3 from, Vector3 at)
    {
        eye.Position = from;
        eye.Basis = Basis.LookingAt(at - from, Vector3.Up);
    }

    /// <summary>Shows words, or none: nothing is drawn over the frames that are measured.</summary>
    internal void Say(string text)
    {
        words.Text = text ?? string.Empty;
        words.Visible = !string.IsNullOrEmpty(text);
    }

    /// <summary>The report stays on the screen, seen by the camera that was there before, if there was one.</summary>
    internal void Keep(string text)
    {
        Say(text);
        Clear();
        if (GodotObject.IsInstanceValid(before)) before.MakeCurrent();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Clear();
        if (GodotObject.IsInstanceValid(before) && before.IsInsideTree()) before.MakeCurrent();
        if (GodotObject.IsInstanceValid(host) && GodotObject.IsInstanceValid(stage)) stage.QueueFree();
    }
}
