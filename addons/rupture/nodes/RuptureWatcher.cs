using Godot;

namespace Rupture;

/// <summary>
/// Hears of everything that breaks, wherever in the scene: connect its signals for a score, a shaking camera, or dust and sound of your own.
/// What one building or object does is told by its own signals. (In C# the events of <see cref="RuptureEvents"/> say the same.)
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureWatcher : Node
{
    /// <summary>Something broke.</summary>
    /// <param name="at">Where.</param>
    /// <param name="energy">What the blow had left to give there, J.</param>
    /// <param name="matter">What broke is made of: "Concrete".</param>
    /// <param name="volume">How much of it broke loose, cubic metres.</param>
    [Signal] public delegate void FracturedEventHandler(Vector3 at, float energy, string matter, float volume);

    /// <summary>A striker struck something that can break.</summary>
    /// <param name="at">Where.</param>
    /// <param name="velocity">How fast it came, m/s.</param>
    [Signal] public delegate void StruckEventHandler(Vector3 at, Vector3 velocity);

    /// <summary>A blast went off.</summary>
    /// <param name="at">Where.</param>
    /// <param name="energy">Its energy, J.</param>
    /// <param name="radius">How far it breaks things, m.</param>
    [Signal] public delegate void ExplodedEventHandler(Vector3 at, float energy, float radius);

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Engine.IsEditorHint()) return;
        RuptureLoop.Need(this);
        RuptureEvents.Fractured += Broke;
        RuptureEvents.Struck += Hit;
        RuptureEvents.Exploded += Blew;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        RuptureEvents.Fractured -= Broke;
        RuptureEvents.Struck -= Hit;
        RuptureEvents.Exploded -= Blew;
        RequestReady();     // (put in the scene again, it begins anew)
    }

    void Broke(UnityEngine.Vector3 at, float energy, RuptureMaterial of, float volume) => EmitSignal(SignalName.Fractured, at.G, energy, of ? of.name : "", volume);

    void Hit(UnityEngine.Vector3 at, UnityEngine.Vector3 velocity) => EmitSignal(SignalName.Struck, at.G, velocity.G);

    void Blew(UnityEngine.Vector3 at, float energy, float radius) => EmitSignal(SignalName.Exploded, at.G, energy, radius);
}
