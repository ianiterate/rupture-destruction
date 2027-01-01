using Godot;
using Rupture.Editor;
using UnityEngine;

namespace Rupture;

/// <summary>What something is made of: how heavy and how strong it is, and how it breaks. Rupture's own are in res://addons/rupture/matter.</summary>
[Tool]
[GlobalClass]
public partial class RuptureMatter : Resource
{
    static readonly Settings settings = Settings.Of(typeof(RuptureMaterial));
    // (Kept: loaded anew at the moment the garbage collector lets go of the last one, Godot loses it.)
    static readonly System.Collections.Generic.Dictionary<string, RuptureMatter> presets = new();
    static RuptureMatter plain;

    Godot.Collections.Array<AudioStream> sounds = new();

    /// <summary>Initializes a new instance of the <see cref="RuptureMatter"/> class.</summary>
    public RuptureMatter() => Kept.Add(this);

    /// <summary>What is heard when something of this breaks, one picked at random. Empty: the Breaking sounds of <see cref="RuptureSounds"/>, which has to be in the scene for either.</summary>
    [Export]
    public Godot.Collections.Array<AudioStream> Sounds
    {
        get => sounds;
        set => (sounds, Numbers.sounds) = (value ?? new(), RuptureSounds.Clips(value ?? new()));
    }

    /// <summary>The numbers themselves.</summary>
    public RuptureMaterial Numbers { get; } = ScriptableObject.CreateInstance<RuptureMaterial>();

    /// <summary>Plain concrete: what everything is made of that does not say otherwise.</summary>
    internal static RuptureMatter Concrete => plain ??= Preset("concrete") ?? new RuptureMatter { ResourceName = "Concrete" };

    /// <summary>One of Rupture's own: concrete, brick, glass, timber or steel.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>It, or null if there is none of that name.</returns>
    public static RuptureMatter Preset(string name)
    {
        if (presets.TryGetValue(name, out var kept) && IsInstanceValid(kept)) return kept;
        string path = $"{Looks.Addon}matter/{name}.tres";
        if (!ResourceLoader.Exists(path)) return null;
        return presets[name] = ResourceLoader.Load<RuptureMatter>(path);
    }

    /// <summary>The numbers, named after the resource.</summary>
    internal RuptureMaterial Named()
    {
        Numbers.name = ResourceName.Length > 0 ? ResourceName : ResourcePath.GetFile().GetBaseName().Capitalize();
        return Numbers;
    }

    /// <summary>What one of its settings does; null if it has none of that name.</summary>
    internal static string Describe(string setting) => settings.Describe(setting);

    /// <inheritdoc />
    public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetPropertyList()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        settings.List(all, Numbers, Applies);
        return all;
    }

    /// <inheritdoc />
    public override Variant _Get(StringName property)
        => settings.TryGet(Numbers, property, out var v) ? v : default;

    /// <inheritdoc />
    public override bool _Set(StringName property, Variant value)
    {
        int seen = settings.Seen(Applies);
        if (!settings.TrySet(Numbers, property, value)) return false;
        if (!Godot.Engine.IsEditorHint()) return true;
        EmitChanged();
        if (seen != settings.Seen(Applies)) NotifyPropertyListChanged();
        return true;
    }

    // (Of its pattern only what that uses is shown.)
    bool Applies(string setting, bool within) => !within || Numbers.style == null || PatternRules.Shows(setting, Numbers.style.pattern);

    /// <inheritdoc />
    public override bool _PropertyCanRevert(StringName property) => settings.TryUsual(property, out _);

    /// <inheritdoc />
    public override Variant _PropertyGetRevert(StringName property) => settings.TryUsual(property, out var v) ? v : default;
}
