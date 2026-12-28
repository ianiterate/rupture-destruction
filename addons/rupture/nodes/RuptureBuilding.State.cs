using System.Collections.Generic;
using Godot;
using Rupture.Baked;

namespace Rupture;

// How it is doing in play, what it tells, and the less usual things that can be done to it.
public partial class RuptureBuilding
{
    /// <summary>It begins to come down, because its storeys gave way or because <see cref="Collapse()"/> was asked for.</summary>
    [Signal] public delegate void CollapseStartedEventHandler();

    /// <summary>With Strain: a part starts to crack under more than it can carry. For creaks and warnings; it gives way soon after unless the load goes.</summary>
    /// <param name="at">Where, in the world.</param>
    /// <param name="share">How much it carries, as a share of what it can.</param>
    [Signal] public delegate void StrainedEventHandler(Godot.Vector3 at, float share);

    /// <summary>With Bending: a beam, a floor or a deck snaps.</summary>
    /// <param name="at">Where, in the world.</param>
    [Signal] public delegate void SnappedEventHandler(Godot.Vector3 at);

    /// <summary>It was put back.</summary>
    [Signal] public delegate void RestoredEventHandler();

    /// <inheritdoc />
    private protected override string Doing
    {
        get
        {
            if (!Live) return null;
            string says = $"Standing: {Live.StandingPieces} of {Live.PieceCount} pieces. The part that is pressed hardest carries {Live.Stress * 100f:0}% of what it can.";
            return Live.Hottest > HeatLimits.Cold ? says + $" The hottest is at {Live.Hottest:0} degrees C." : says;
        }
    }

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [
        new("Collapse", nameof(Collapse), "Bring it down now, from the bottom up, over three seconds."), new("Restore", nameof(Restore), "Put it back whole.")];

    void Tell(BakedBuilding live)
    {
        live.Broke += (count, at) => EmitSignal(SignalName.Broke, count, at.G);
        live.CollapseStarted += _ => EmitSignal(SignalName.CollapseStarted);
        live.Strained += (_, at, share) => EmitSignal(SignalName.Strained, at.G, share);
        live.Snapped += (_, at) => EmitSignal(SignalName.Snapped, at.G);
        live.Restored += _ => EmitSignal(SignalName.Restored);
    }

    /// <summary>Whether it is in play and can be struck.</summary>
    public bool IsReady => Live && Live.IsReady;

    /// <summary>How near its most loaded storey is to giving way: 0 untouched, 1 and it goes. (As of the last blow.)</summary>
    public float Stress => Live ? Live.Stress : 0f;

    /// <summary>The height of that storey in the world, m.</summary>
    public float StressHeight => Live ? Live.StressHeight : 0f;

    /// <summary>The box round it as it stood whole, in the world, m.</summary>
    public Aabb WorldBounds => Live ? new Aabb(Live.WorldBounds.min.G, Live.WorldBounds.size.G) : new Aabb(GlobalPosition, Godot.Vector3.Zero);

    /// <summary>How long a push must last to count in full, s: the blow of something that weighs m and stops at speed v is a push of m v / BlowTime for <see cref="Loaded"/>.</summary>
    public float BlowTime => Live ? Live.BlowTime : 1f;

    /// <summary>Its hottest part, degrees C.</summary>
    public float Hottest => Live ? Live.Hottest : HeatLimits.Cold;

    /// <summary>The building that a ray or a query met: what stands of it, or a part that fell off. (Its bodies are Rupture's own, so "collider" of what a query gives is empty.)</summary>
    /// <param name="body">The body it met: "rid" of what the query gives.</param>
    /// <returns>It, or null if the body is of no building.</returns>
    public static RuptureBuilding Of(Rid body) => UnityEngine.Adopted.Find(body) is { shapes.Count: > 0 } met && BakedBuilding.Of(met.shapes[0]) is { } live && live ? live.gameObject.Node as RuptureBuilding : null;

    /// <summary>Parts of all buildings that move now. How many may is Max Bodies of <see cref="RuptureLimits"/>.</summary>
    public static int MovingParts => BakedBuilding.ActiveBodies;

    /// <summary>Parts of all buildings that came to rest and still lie there as bodies.</summary>
    public static int SettledParts => BakedBuilding.FrozenBodies;

    /// <summary>How hot the part nearest to a point is, degrees C.</summary>
    /// <param name="point">In the world.</param>
    public float TemperatureAt(Godot.Vector3 point) => Live ? Live.TemperatureAt(UnityEngine.Vector3.From(point)) : HeatLimits.Cold;

    /// <summary>With Strain: how much the standing part nearest to a point carries, as a share of the most it can. Over 1 it is wearing down.</summary>
    /// <param name="point">In the world.</param>
    public float StrainAt(Godot.Vector3 point) => Live ? Live.StrainAt(UnityEngine.Vector3.From(point)) : 0f;

    /// <summary>Something heavy of your own has come down on it: its weight bears on the storeys under that point for the next second and a half.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="weight">kg.</param>
    /// <param name="push">Which way it pushes as well, and how hard, N. Its level part counts: it turns the storeys below over.</param>
    public void Loaded(Godot.Vector3 point, float weight, Godot.Vector3 push) { if (Live) Live.Loaded(UnityEngine.Vector3.From(point), weight, UnityEngine.Vector3.From(push)); }

    /// <summary>Brings it down in an order of your own.</summary>
    /// <param name="share">How much of it, 0 to 1.</param>
    /// <param name="seconds">How long the cutting takes.</param>
    /// <param name="order">Which parts go first.</param>
    /// <param name="seed">For <see cref="CollapseOrder.Random"/>: another number, another order.</param>
    /// <returns>How many pieces will give way.</returns>
    public int Collapse(float share, float seconds, CollapseOrder order, int seed) => Live ? Live.Collapse(share, seconds, order, seed) : 0;

    /// <summary>Stops a collapse that was asked for: what has not given way yet keeps standing, if it is still held up.</summary>
    public void StopCollapse() { if (Live) Live.StopCollapse(); }

    /// <summary>Cuts it with a beam that swept from one direction to another since the last step: a laser of your own.</summary>
    /// <param name="from">Where the beam starts, in the world.</param>
    /// <param name="before">Where it pointed.</param>
    /// <param name="now">Where it points now, less than half a turn further.</param>
    /// <param name="reach">How far it goes, m.</param>
    /// <param name="width">How wide the cut is, m. At least one layer of pieces goes.</param>
    /// <returns>The mass cut loose, kg.</returns>
    public float Slice(Godot.Vector3 from, Godot.Vector3 before, Godot.Vector3 now, float reach, float width)
        => Live ? Live.Slice(UnityEngine.Vector3.From(from), UnityEngine.Vector3.From(before), UnityEngine.Vector3.From(now), reach, width) : 0f;
}
