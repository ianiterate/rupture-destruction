using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Sound for everything that breaks: one in the scene, with some sounds in it, and every break, strike and blast is heard where it
/// happens, louder the more broke. Nothing has to be connected.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureSounds : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureSounds"/> class.</summary>
    public RuptureSounds() : base(new RuptureSound()) { }

    /// <summary>Played when something breaks, one picked at random. What a matter has for sounds of its own comes first.</summary>
    [ExportGroup("Sounds")]
    [Export] public Godot.Collections.Array<AudioStream> Breaking { get; set; } = new();

    /// <summary>Played when a striker breaks into something, one picked at random.</summary>
    [Export] public Godot.Collections.Array<AudioStream> Striking { get; set; } = new();

    /// <summary>Played when a blast goes off, one picked at random.</summary>
    [Export] public Godot.Collections.Array<AudioStream> Blasting { get; set; } = new();

    /// <summary>The audio bus they play on, so that your volume for effects holds for them too.</summary>
    [Export] public StringName Bus { get; set; } = "Master";

    /// <summary>How many sounds it has played.</summary>
    public int Played => (Component as RuptureSound)?.Played ?? 0;

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureSound>();

    private protected override void Prepare()
    {
        var sound = (RuptureSound)Component;
        sound.breaking = Clips(Breaking);
        sound.striking = Clips(Striking);
        sound.blasting = Clips(Blasting);
        sound.output = new UnityEngine.Audio.AudioMixerGroup { name = Bus };
    }

    /// <summary>The game's sounds as Rupture's code has them.</summary>
    internal static AudioClip[] Clips(IEnumerable<AudioStream> streams)
    {
        var clips = new List<AudioClip>();
        foreach (var stream in streams) if (stream != null) clips.Add(new AudioClip(stream));
        return clips.ToArray();
    }

    // (The buses there are, to pick from.)
    /// <inheritdoc />
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsStringName() != PropertyName.Bus) return;
        var names = new List<string>();
        for (int i = 0; i < AudioServer.BusCount; i++) names.Add(AudioServer.GetBusName(i));
        property["hint"] = (int)PropertyHint.Enum;
        property["hint_string"] = string.Join(",", names);
    }
}
