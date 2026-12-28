using Godot;

namespace UnityEngine;

/// <summary>Plays a sound at a place. In Godot a node does that, which is made the first time it plays.</summary>
public sealed class AudioSource : Component
{
    AudioStreamPlayer3D player;

    public AudioClip clip { get; set; }
    public float volume { get; set; } = 1f;
    public float pitch { get; set; } = 1f;
    public float maxDistance { get; set; } = 500f;
    public float minDistance { get; set; } = 1f;
    public float spatialBlend { get; set; }
    public bool playOnAwake { get; set; }
    public AudioRolloffMode rolloffMode { get; set; }
    public Audio.AudioMixerGroup outputAudioMixerGroup { get; set; }

    public void Play()
    {
        if (Stage.Nodes is not { } nodes || !nodes.IsInsideTree()) return;
        player ??= Player(nodes);
        player.GlobalPosition = transform.position.G;
        player.Stream = clip.stream;
        player.VolumeLinear = volume;
        player.PitchScale = Mathf.Max(0.01f, pitch);
        // (In a straight line from as loud as it is down to nothing, as far as it is heard.)
        player.AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled;
        player.MaxDistance = maxDistance;
        player.Bus = outputAudioMixerGroup ? outputAudioMixerGroup.name : "Master";
        player.Play();
    }

    static AudioStreamPlayer3D Player(Node under)
    {
        var made = new AudioStreamPlayer3D { Name = "RuptureSound" };
        under.AddChild(made);
        return made;
    }

    internal override void OnGone()
    {
        if (isGone) return;
        if (GodotObject.IsInstanceValid(player)) player.QueueFree();
        base.OnGone();
    }
}

public enum AudioRolloffMode { Logarithmic, Linear, Custom }
