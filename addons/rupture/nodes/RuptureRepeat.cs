using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>
/// The same blows, the same collapse, round after round. Put one in a level: RestoreAll then puts everything into a new world, as if the
/// level had just been loaded. Without it every round inherits the order in which the last one left the physics engine's lists, and that alone
/// lets a building come down another way. Repeats are exact on one computer; between kinds of processor small differences remain.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureRepeat : Node, IPlayed
{
    /// <inheritdoc />
    string IPlayed.Doing => $"This round has gone on for {RuptureWorld.Now:0.0} s.";

    /// <inheritdoc />
    IReadOnlyList<PlayButton> IPlayed.Buttons { get; } = [new("Renew", nameof(Renew), "A new physics world, as if the level had just been loaded.")];

    /// <summary>
    /// A round begins, in a new world. What was kept of the old one, its Space or its DirectSpaceState, is asked for again now with GetWorld3D.
    /// </summary>
    [Signal] public delegate void RoundBeganEventHandler();

    /// <summary>
    /// Begins a new round at the start of the next physics step. <see cref="RuptureBuilding.RestoreAll"/>, <see cref="RuptureObject.RestoreAll"/>
    /// and <see cref="RuptureLimits.RestoreAll"/> do it; call it when a game puts its level back some other way. Put everything else back, a ball or a
    /// vehicle, before that step: a round is the same as the last one only if all begins where it did.
    /// </summary>
    public static void Renew() => RuptureWorld.Renew();

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Engine.IsEditorHint()) return;
        RuptureLoop.Need(this);
        if (!RuptureWorld.Keep(this)) GD.PushWarning($"{Name}: a level has one RuptureRepeat; this one does nothing.");
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        RuptureWorld.Leave(this);
        RequestReady();     // (put in the scene again, it begins anew)
    }

    internal void Tell() => EmitSignal(SignalName.RoundBegan);
}
