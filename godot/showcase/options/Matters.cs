using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>The five materials that come with Rupture.</summary>
static class Matters
{
    internal static readonly string[] Names = ["Concrete", "Brick", "Glass", "Timber", "Steel"];

    static string PathOf(string name) => $"res://addons/rupture/matter/{name.ToLowerInvariant()}.tres";

    internal static RuptureMatter Named(string name) => RuptureMatter.Preset(name.ToLowerInvariant());

    /// <summary>What a material is called; one that is not set is concrete.</summary>
    internal static string NameOf(GodotObject one) => one is Resource made ? Array.Find(Names, name => PathOf(name) == made.ResourcePath) ?? "Own" : Names[0];
}
