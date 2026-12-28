using System.Linq;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>A shockwave that starts where the mouse points and runs outward: whatever it passes takes its damage and its push.</summary>
public partial class ShockTool : HandTool
{
    readonly RuptureZone pattern = new() { Name = "Shockwave" };

    /// <inheritdoc />
    internal override string Title => "Shockwave";

    /// <inheritdoc />
    internal override string Hint => "Click: a wave runs outward from there";

    /// <inheritdoc />
    protected override GodotObject Works => pattern;

    /// <inheritdoc />
    protected override string[] First => ["damage", "radius", "wave_speed", "wave_length", "falloff", "outward", "lift", "weaken", "noise"];

    /// <inheritdoc />
    public override void _Ready()
    {
        // (As the ready-made one: near by it takes walls along, far off only glass.)
        RuptureSamples.Give(pattern, ("from_start", false), ("damage", 160f), ("radius", 18f), ("wave_speed", 45f), ("wave_length", 3f), ("falloff", (int)BlastFalloff.Quick), ("outward", 260f), ("lift", 25f));
        AddChild(pattern);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        if (!aim.Met) return;
        var wave = new RuptureZone();
        foreach (var one in Subject.Options.Where(one => one.IsOwn)) wave.Set(one.Name, one.Value);
        var look = new Shock();
        Thrown.AddChild(wave);
        Thrown.AddChild(look);
        wave.GlobalPosition = aim.Point + Vector3.Up * 0.8f;
        wave.Fire();
        look.At(aim.Point, wave.Get("radius").AsSingle(), wave.Get("wave_speed").AsSingle(), wave.Get("delay").AsSingle());
        In.Common.Eye.Shake(0.55f);
        In.Common.Sounds.Play("explosion", aim.Point, 0.4f);
        GetTree().CreateTimer(8.0).Timeout += () => { foreach (var one in new Node[] { look, wave }) if (IsInstanceValid(one)) one.QueueFree(); };
    }
}
