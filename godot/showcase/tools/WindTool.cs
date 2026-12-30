using Godot;

namespace Rupture.Showcase;

/// <summary>A gale, the way the camera looks: it takes what is loose along.</summary>
public partial class WindTool : HandTool
{
    readonly RuptureWindBox wind = new() { Name = "Wind", Enabled = false };
    readonly Streaks streaks = new();
    readonly Hum blows = new("wind", 0.7f) { Fade = 0.5f };

    /// <inheritdoc />
    internal override string Title => "Wind";

    /// <inheritdoc />
    internal override string Hint => "Hold: blow. It moves only what is loose";

    /// <inheritdoc />
    protected override GodotObject Works => wind;

    /// <inheritdoc />
    protected override string[] First => ["strength", "gusts", "size", "heaviest", "gust_size", "gust_speed", "moves_dust"];

    /// <inheritdoc />
    public override void _Ready()
    {
        wind.Set("strength", 16f);
        wind.Set("size", new Vector3(12f, 7f, 16f));
        AddChild(wind);
        streaks.Position = Vector3.Back * 8f;
        wind.AddChild(streaks);
        wind.AddChild(blows);
    }

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        wind.Enabled = streaks.Blows = true;
        blows.Strength = 1f;
        wind.GlobalTransform = new Transform3D(Basis.LookingAt(aim.Flat), aim.Point with { Y = 3.4f });
    }

    /// <inheritdoc />
    internal override void Let()
    {
        wind.Enabled = streaks.Blows = false;
        blows.Strength = 0f;
    }
}
