using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>The addon's own shaders (looks/), each loaded once.</summary>
static class Looks
{
    /// <summary>Where the addon is in a project.</summary>
    internal const string Addon = "res://addons/rupture/";

    const string Folder = Addon + "looks/";
    static readonly Dictionary<string, Shader> all = new();

    internal static Shader Shader(string name)
    {
        if (!all.TryGetValue(name, out var shader)) all[name] = shader = GD.Load<Shader>(Folder + name + ".gdshader");
        return shader;
    }

    /// <summary>One of the addon's own pictures (looks/).</summary>
    internal static Texture2D Picture(string name) => GD.Load<Texture2D>(Folder + name + ".png");

    internal static void Forget()
    {
        foreach (var shader in all.Values) shader.Dispose();
        all.Clear();
    }
}
