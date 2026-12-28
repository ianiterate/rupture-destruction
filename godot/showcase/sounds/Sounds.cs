using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// What is heard in the hall. Breaks and blasts are Rupture's own to play (<see cref="Breaks"/>), each matter with its sound; this adds what tools do, and
/// the roar when a great deal comes down at once.
/// </summary>
public partial class Sounds : Node3D
{
    const int Voices = 16;
    const float Much = 7f, Between = 2.6f, Forgets = 9f;     // m3 broken in a short while, s, m3/s

    static readonly string[] matters = ["concrete", "brick", "glass", "timber", "steel"];

    readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[Voices];
    readonly AudioStreamPlayer air = new() { Name = "Air", Bus = Clips.Hall, VolumeDb = -24f };
    Vector3 middle;
    float broken;
    double clock, roared = -Between, dented;
    int next;

    /// <summary>What plays for all that breaks and goes off.</summary>
    internal RuptureSounds Breaks { get; } = new() { Name = "Breaks" };

    /// <inheritdoc />
    public override void _Ready()
    {
        Clips.Buses();
        foreach (string one in matters) RuptureMatter.Preset(one).Sounds = new() { Clips.One($"break_{one}") };
        (Breaks.Bus, Breaks.Breaking, Breaks.Blasting) = (Clips.Hall, new() { Clips.One("break_concrete") }, new() { Clips.One("explosion") });
        foreach (var (name, value) in new (string, Variant)[] { ("volume", 0.9f), ("voices", 14), ("range", 130f), ("silent_below", 0.0008f), ("gap", 0.045f) }) Breaks.Set(name, value);
        AddChild(Breaks);
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = new AudioStreamPlayer3D { Bus = Clips.Hall, UnitSize = 13f, MaxDistance = 130f };
            AddChild(voices[i]);
        }

        air.Stream = Clips.Loop("hall");
        AddChild(air);
        air.Play();
        RuptureEvents.Fractured += Heard;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        RuptureEvents.Fractured -= Heard;
        // (The matters are Rupture's own files: they are left as they were.)
        foreach (string one in matters) RuptureMatter.Preset(one).Sounds = new();
    }

    void Heard(UnityEngine.Vector3 at, float energy, RuptureMaterial matter, float volume)
    {
        var there = new Vector3(at.x, at.y, at.z);
        middle = broken > 0f ? middle.Lerp(there, volume / (broken + volume)) : there;
        broken += volume;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        // (What is heard goes as slowly as what is seen, as far as it can be told what it is.)
        AudioServer.PlaybackSpeedScale = Mathf.Clamp((float)Math.Sqrt(Engine.TimeScale), 0.4f, 1f);
        clock += delta;
        if (broken > Much && clock - roared > Between)
        {
            Play(broken > Much * 3f ? "collapse_large" : "collapse_medium", middle, 1f);
            roared = clock;
            broken = 0f;
        }

        broken = Mathf.Max(0f, broken - Forgets * (float)delta);
    }

    /// <summary>Steel was dented. Of many at once, a few are heard.</summary>
    /// <param name="at">Where, in the hall.</param>
    internal void Dent(Vector3 at)
    {
        if (clock - dented < 0.05) return;
        dented = clock;
        Play("dent", at, 0.4f, 0.16f);
    }

    /// <summary>Plays a sound once.</summary>
    /// <param name="name">Its file.</param>
    /// <param name="at">Where, in the hall.</param>
    /// <param name="loud">0 to 1.</param>
    /// <param name="vary">How much its pitch varies.</param>
    internal void Play(string name, Vector3 at, float loud, float vary = 0.06f)
    {
        if (loud <= 0f) return;
        next = (next + 1) % Voices;
        var voice = voices[next];
        (voice.Stream, voice.GlobalPosition, voice.VolumeDb, voice.PitchScale) = (Clips.One(name), at, Mathf.LinearToDb(loud), 1f + (GD.Randf() * 2f - 1f) * vary);
        voice.Play();
    }
}
