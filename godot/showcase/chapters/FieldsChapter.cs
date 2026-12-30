using System.Collections.Generic;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>
/// What a field does to all that is in it. An earthquake under a low building and a high one, each of which sways at its own rate; a shockwave
/// to set off anywhere; and one that holds still in mid-air whatever comes loose.
/// </summary>
public partial class FieldsChapter : Chapter
{
    static readonly (string Says, float Shake, float Rate)[] quakes = [("Slow quake", 0.3f, 1.9f), ("Quick quake", 0.42f, 5f), ("Strong quake", 0.7f, 3f)];

    readonly RuptureZone quake = new() { Name = "Quake" }, hold = new() { Name = "Hold" };
    readonly Seismograph graph = new() { Name = "Seismograph", Position = new Vector3(-6.9f, 0f, 7.6f), Rotation = new Vector3(0f, 0.32f, 0f) };
    readonly Hum rumble = new("fire", 1f) { Fade = 0.5f, PitchScale = 0.32f };
    RuptureBuilding low, high;

    /// <inheritdoc />
    internal override View View => new(new Vector3(0.9f, 7.9f, 0f), -21f, 4f, 36f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Shockwave", "Twister", "Charge", "Ball", "Rocket"];

    /// <inheritdoc />
    internal override string Status => $"The low building: {low.StandingShare:P0} stands. The high one: {high.StandingShare:P0}." + (graph.Felt > 0.01f ? $" The ground shakes at {graph.Felt:P0} of gravity." : "") + (hold.Acting ? " What is loose is held." : "");

    /// <inheritdoc />
    protected override void Build()
    {
        Zones();
        low = Raise("low", new Vector3(-4.7f, 0f, -2.6f));
        high = Raise("high", new Vector3(4.4f, 0f, -2.6f));
        foreach (var (title, one) in new[] { ("Low building", low), ("High building", high) }) Offer(title, one, "large_to_small", "strain", "safety", "ragged_break", "bending", "landing_crack_reach");
        Breaks("Crates", i => Stock.Crate(0.9f, i + 1), [new(1.2f, 0f, 5.2f), new(2.3f, 0f, 5.5f), new(1.7f, 0.9f, 5.3f)], "pieces", "toughness", "hold_together");
        for (int i = 0; i < 4; i++) AddChild(new Cone { Name = $"Cone{i + 1}", Position = new Vector3(-3.6f + i * 1.15f, 0f, 6.1f + i % 2 * 0.35f) });
        AddChild(graph);
        AddChild(rumble);
        foreach (var one in quakes) Offer(one.Says, () => Quake(one.Shake, one.Rate));
        Offer("Hold what is loose, let go", () => { if (hold.Acting) hold.Stop(); else hold.Fire(); });
    }

    // Both reach as far as the bay does, and no farther.
    void Zones()
    {
        foreach (var one in new[] { quake, hold })
        {
            RuptureSamples.Give(one, ("from_start", false), ("outward", 0f), ("shape", (int)FieldShape.Box), ("size", new Vector3(20f, 26f, 21f)), ("falloff", (int)BlastFalloff.None));
            one.Position = Vector3.Up * 11f;
        }

        RuptureSamples.Give(quake, ("shake", quakes[0].Shake), ("shake_rate", quakes[0].Rate), ("lasts", 9f));
        RuptureSamples.Give(hold, ("hold", true));
        AddChild(quake);
        AddChild(hold);
        Offer("Earthquake", quake, "shake", "shake_rate", "lasts", "weaken", "wave_speed", "wave_length", "load", "damage");
        Offer("Hold", hold, "hold", "lasts", "lift", "spin", "outward", "forward", "heaviest", "wakes_rubble", "temperature");
    }

    void Quake(float shake, float rate)
    {
        Set(quake, ("shake", shake), ("shake_rate", rate));
        quake.Fire();
    }

    /// <inheritdoc />
    public override void _Process(double delta) => rumble.Strength = Mathf.Clamp(graph.Felt * 2f, 0f, 1f);

    /// <inheritdoc />
    internal override void Leave() => Still();

    void Still()
    {
        quake.Stop();
        hold.Stop();
        graph.Clear();
    }

    /// <inheritdoc />
    internal override void Restore()
    {
        base.Restore();
        Still();
    }
}
