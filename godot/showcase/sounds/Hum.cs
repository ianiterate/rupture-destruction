using Godot;

namespace Rupture.Showcase;

/// <summary>A sound that goes on for as long as something runs: a saw, a fire, an engine. It swells and dies away.</summary>
public partial class Hum : AudioStreamPlayer3D
{
    readonly string clip;
    readonly float loud;
    float share;

    /// <summary>Initializes a new instance of the <see cref="Hum"/> class.</summary>
    public Hum() : this("hall", 0.5f) { }

    /// <summary>Initializes a new instance of the <see cref="Hum"/> class.</summary>
    /// <param name="clip">The sound.</param>
    /// <param name="loud">How loud it is, 0 to 1.</param>
    internal Hum(string clip, float loud) => (this.clip, this.loud) = (clip, loud);

    /// <summary>How much of it is heard: 0 nothing, 1 all.</summary>
    internal float Strength { get; set; }

    /// <summary>How long it takes to come and to go, s.</summary>
    internal float Fade { get; init; } = 0.12f;

    /// <inheritdoc />
    public override void _Ready()
    {
        Stream = Clips.Loop(clip);
        Bus = Clips.Hall;
        (UnitSize, MaxDistance, VolumeDb) = (13f, 120f, -80f);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        share = Mathf.MoveToward(share, Strength, (float)Clock.Real(delta) / Fade);
        if (share > 0f != Playing)
        {
            if (share > 0f) Play(GD.Randf() * (float)Stream.GetLength());
            else Stop();
        }

        VolumeDb = Mathf.LinearToDb(Mathf.Max(1e-4f, share * loud));
    }
}
