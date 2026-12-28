namespace UnityEngine;

/// <summary>What a material is drawn by. Every one of Godot's materials can be drawn here.</summary>
public sealed class Shader : Object
{
    internal static readonly Shader Any = new();
    Shader() { }
    public bool isSupported => !isGone;
}
