using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// The base of Rupture's nodes: it holds one of Rupture's own components, and shows that component's settings in the inspector
/// as its own.
/// </summary>
[Tool]
public abstract partial class RuptureNode : Node3D, IPlayed
{
    readonly Settings settings;
    int seen;       // which of its settings the inspector shows

    /// <summary>Its settings, in the editor and in play. It only holds them: it is never in play itself.</summary>
    private protected MonoBehaviour Asked { get; }

    /// <summary>The component in play; null in the editor.</summary>
    private protected MonoBehaviour Component { get; set; }

    private protected RuptureNode(MonoBehaviour asked, Settings settings)
    {
        Asked = asked;
        this.settings = settings;
    }

    /// <summary>Gives the component in play what was set.</summary>
    private protected void HandOver() => HandOver(Component);

    /// <summary>Gives a component what was set here.</summary>
    private protected void HandOver(MonoBehaviour to)
    {
        settings.Copy(Asked, to);
        Adapt(to);
    }

    /// <summary>What a setting means here and not to the component, put right on the component.</summary>
    /// <param name="to">The component, which was just given its settings.</param>
    private protected virtual void Adapt(MonoBehaviour to) { }

    /// <summary>Whose settings are read when they are asked for.</summary>
    private protected virtual MonoBehaviour Read => Component ? Component : Asked;

    /// <summary>How often a setting was changed: another number, and what was made of them is out of date.</summary>
    internal int Edits { get; private set; }

    /// <summary>In a line: what it is doing now, for the inspector while the game runs.</summary>
    private protected virtual string Doing => (Component as RuptureComponent)?.Status;

    /// <summary>What it can be made to do from the inspector while the game runs.</summary>
    private protected virtual IReadOnlyList<PlayButton> Buttons => [];

    /// <inheritdoc />
    string IPlayed.Doing => Doing;

    /// <inheritdoc />
    IReadOnlyList<PlayButton> IPlayed.Buttons => Buttons;

    /// <summary>What a blade cuts of it; null if it cannot be cut.</summary>
    internal IRuptureBladeTarget Cuttable => Component ? Component as IRuptureBladeTarget : null;

    /// <summary>Its settings, as the class of ours they belong to.</summary>
    /// <typeparam name="T">That class; another gives null.</typeparam>
    internal T Asks<T>()
        where T : MonoBehaviour => Asked as T;

    /// <summary>Whether one of its settings does something as the others are now. One that does not is not shown.</summary>
    /// <param name="setting">Its name in the class.</param>
    /// <param name="within">Whether it is one of a class that this holds, such as the pattern.</param>
    private protected virtual bool Applies(string setting, bool within) => true;

    /// <summary>A setting is another now.</summary>
    private protected virtual void Changed() { }

    /// <summary>What one of its settings does; null if it has none of that name.</summary>
    internal string Describe(string setting) => settings.Describe(setting);

    // (What is put under it, or taken away, can be what it lacked.)
    /// <inheritdoc />
    public override void _Notification(int what) { if (what == NotificationChildOrderChanged && Godot.Engine.IsEditorHint() && IsInsideTree()) UpdateConfigurationWarnings(); }

    /// <inheritdoc />
    public override string[] _GetConfigurationWarnings() => RuptureChecker.About(this);

    /// <inheritdoc />
    public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetPropertyList()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        settings.List(all, Asked, Applies);
        seen = settings.Seen(Applies);
        return all;
    }

    /// <inheritdoc />
    public override Variant _Get(StringName property) => settings.TryGet(Read, property, out var v) ? v : default;

    /// <inheritdoc />
    public override bool _Set(StringName property, Variant value)
    {
        if (!settings.TrySet(Asked, property, value)) return false;
        if (Component)
        {
            settings.TrySet(Component, property, value);
            Adapt(Component);
        }

        Edits++;
        Changed();
        if (!Godot.Engine.IsEditorHint() || !IsInsideTree()) return true;
        UpdateConfigurationWarnings();
        if (seen != settings.Seen(Applies)) NotifyPropertyListChanged();
        return true;
    }

    /// <inheritdoc />
    public override bool _PropertyCanRevert(StringName property) => settings.TryUsual(property, out _);

    /// <inheritdoc />
    public override Variant _PropertyGetRevert(StringName property) => settings.TryUsual(property, out var v) ? v : default;
}
