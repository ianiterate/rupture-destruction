using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>The sound files, and the two buses they are played on.</summary>
static class Clips
{
    /// <summary>What happens in the hall, with the hall's echo.</summary>
    internal const string Hall = "Hall";

    /// <summary>The buttons.</summary>
    internal const string Interface = "Interface";

    static readonly Dictionary<string, AudioStreamWav> all = new();

    /// <summary>A sound, by the name of its file.</summary>
    internal static AudioStreamWav One(string name)
    {
        if (!all.TryGetValue(name, out var clip)) all[name] = clip = GD.Load<AudioStreamWav>($"res://showcase/sounds/{name}.wav");
        return clip;
    }

    /// <summary>One that goes on and on.</summary>
    internal static AudioStreamWav Loop(string name)
    {
        var clip = One(name + "_loop");
        (clip.LoopMode, clip.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, (int)(clip.GetLength() * clip.MixRate));
        return clip;
    }

    /// <summary>Makes the buses, once.</summary>
    internal static void Buses()
    {
        if (AudioServer.GetBusIndex(Hall) >= 0) return;
        foreach (string name in new[] { Hall, Interface })
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, name);
            AudioServer.SetBusSend(AudioServer.BusCount - 1, "Master");
        }

        int hall = AudioServer.GetBusIndex(Hall);
        AudioServer.AddBusEffect(hall, new AudioEffectReverb { RoomSize = 0.78f, Damping = 0.55f, Spread = 1f, Hipass = 0.12f, Dry = 1f, Wet = 0.16f, PredelayMsec = 38f });
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
    }
}
