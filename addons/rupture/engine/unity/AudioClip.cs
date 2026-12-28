using Godot;

namespace UnityEngine;

/// <summary>One of the game's sounds.</summary>
public sealed class AudioClip : Object
{
    internal readonly AudioStream stream;

    internal AudioClip(AudioStream stream)
    {
        this.stream = stream;
        name = stream.ResourceName;
        length = (float)stream.GetLength();
    }

    /// <summary>How long it lasts, s.</summary>
    public float length { get; }
}
