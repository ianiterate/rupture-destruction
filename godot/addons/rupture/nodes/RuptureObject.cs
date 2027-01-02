using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// One object that breaks: a statue, a column, a vase, a pane of glass, a crate. Put its MeshInstance3D under it, closed and with
/// thickness; nothing has to be baked. It is cut into pieces by itself as the scene starts, and breaks when it is struck hard
/// enough for what it is made of. More than one mesh under it break together, as one. A mesh with a skeleton breaks in the pose
/// its bones have it in.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureObject : RuptureMeshNode
{
    /// <summary>Initializes a new instance of the <see cref="RuptureObject"/> class.</summary>
    public RuptureObject() : base(Fresh(), settings) { }

    static readonly Settings settings = Settings.Like(Fresh()).Under(headings);

    // (As it is when it is added in Unity's editor: the pieces look like what they were cut from.)
    static BreakableObject Fresh() => new() { keepSurface = true };

    /// <summary>It broke.</summary>
    /// <param name="at">Where it was struck, in the world.</param>
    [Signal] public delegate void BrokenEventHandler(Godot.Vector3 at);

    /// <summary>A blow left damage without breaking anything (see Damage Adds Up).</summary>
    /// <param name="damage">What it has taken so far, J.</param>
    [Signal] public delegate void DamagedEventHandler(float damage);

    /// <summary>It was sliced: by a blade, or by <see cref="Slice(Godot.Plane, float)"/>.</summary>
    /// <param name="parts">Into how many parts. 0: the blade missed after all.</param>
    [Signal] public delegate void SlicedEventHandler(int parts);

    /// <summary>It was put back whole.</summary>
    [Signal] public delegate void RestoredEventHandler();

    /// <summary>Drawn on the faces that breaking opens. Empty: a rough grey, and for glass its own surface.</summary>
    [Export] public Godot.Material Inside { get; set; }

    /// <summary>
    /// What this one is fixed to, as tiles are to plaster and plaster is to a wall. A piece of it holds on while there is enough of that behind it, and
    /// falls when that is gone; it does not stand on its own base. Each breaks by itself, as tough as its own material. With Hold Together.
    /// </summary>
    [Export] public RuptureObject FixedTo { get; set; }

    /// <summary>The object in play, with everything Rupture can do to it; null in the editor and when it has no mesh.</summary>
    public BreakableObject Live => Here as BreakableObject;

    /// <summary>Whether it has broken.</summary>
    public bool IsBroken => Live is { } live && live.IsBroken;

    /// <summary>Whether it is cut already, so that a blow breaks it with no pause. It is a moment after the scene starts.</summary>
    public bool IsReady => Live is { } live && live.IsReady;

    /// <summary>Whether its pieces are made as well, and wait for the first blow (see <c>pieces_ahead</c> on a <see cref="RuptureLimits"/>). A level can wait for it before play starts.</summary>
    public bool PiecesWait => Live is { } live && live.PiecesWait;

    /// <summary>
    /// Has it cut before all others that still wait for it, for what the player comes to next. Objects are cut a few at a time, in the order they
    /// entered the scene; one that is struck goes first by itself. Nothing happens if it is cut already.
    /// </summary>
    public void CutNext() => Live?.CutNext();

    /// <summary>What it weighs, kg.</summary>
    public float Mass => Live?.Mass ?? 0f;

    /// <summary>What a blow must bring to break it, J.</summary>
    public float BreakEnergy => Live?.BreakEnergy ?? 0f;

    /// <summary>How many pieces of it have come loose.</summary>
    public int LoosePieces => Live?.Pieces.Count ?? 0;

    /// <summary>Breaks it, now, however little it was struck.</summary>
    /// <param name="point">Where it is struck, in the world.</param>
    /// <param name="velocity">How fast what strikes it goes, m/s: the pieces near the point are thrown with it.</param>
    public void Break(Godot.Vector3 point, Godot.Vector3 velocity) => Live?.Break(UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(velocity));

    /// <summary>Breaks it, now, and lets the pieces drop.</summary>
    /// <param name="point">Where it is struck, in the world.</param>
    public void Break(Godot.Vector3 point) => Break(point, Godot.Vector3.Zero);

    /// <summary>A blow: it breaks off what its energy can, or nothing if it is too weak.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="velocity">The speed the pieces near the point are thrown with, m/s.</param>
    /// <param name="energy">J.</param>
    /// <returns>Whether anything came loose.</returns>
    public bool Strike(Godot.Vector3 point, Godot.Vector3 velocity, float energy) => Live is { } live && live.Strike(UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(velocity), energy);

    /// <summary>Hurts it: a bullet, a tool, a spell. What it takes adds up, and once it is enough it breaks.</summary>
    /// <param name="energy">J.</param>
    /// <param name="point">Where, in the world.</param>
    /// <param name="velocity">The speed the pieces near the point are thrown with, m/s.</param>
    /// <returns>Whether anything broke.</returns>
    public bool ApplyDamage(float energy, Godot.Vector3 point, Godot.Vector3 velocity) => Live is { } live && live.ApplyDamage(energy, UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(velocity));

    /// <summary>Cuts it along a plane, now. Each part is a body of its own, and can be cut and broken again.</summary>
    /// <param name="plane">The plane, in the world.</param>
    /// <param name="apart">How fast the two sides part, m/s.</param>
    /// <returns>How many parts there are now; 0 if the plane misses it.</returns>
    public int Slice(Godot.Plane plane, float apart) => Live?.Slice(new UnityEngine.Plane(UnityEngine.Vector3.From(plane.Normal), -plane.D), apart).Count ?? 0;

    /// <summary>Cuts it with a shape, now: a hole is carved out, or both sides are kept, or only what is inside. Each part that stays can be cut and broken again.</summary>
    /// <param name="shape">The shape: a convex mesh, such as a box, a cylinder or a wedge.</param>
    /// <param name="at">Where the shape is, in the world.</param>
    /// <param name="mode">What stays.</param>
    /// <returns>How many parts there are now; 0 if the shape misses it.</returns>
    public int Cut(Godot.Mesh shape, Transform3D at, ShapeCut mode) => Live?.Cut(ShapeMesh.Read(shape, Transform3D.Identity), Matrix4x4.From(at), mode).Count ?? 0;

    /// <summary>Puts it back whole, where it stood at the start.</summary>
    public void Restore() => Live?.Restore();

    /// <summary>Puts every broken object in the scene back whole.</summary>
    /// <returns>How many were put back.</returns>
    public static int RestoreAll() => BreakableObject.RestoreAll();

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint() || !Enter()) return;
        Loop.Hold();
        var made = Body.Enter(Moves);
        var live = made.AddComponent<BreakableObject>();
        Component = live;
        Prepare(live, Body);
        RuptureMeltable.Under(this)?.Join(made);
        Loop.Release();
        Body.Weigh(live.Mass);
        Fix(live);
        live.Broken += (_, at) => EmitSignal(SignalName.Broken, at.G);
        live.Damaged += (_, damage) => EmitSignal(SignalName.Damaged, damage);
        live.Sliced += (_, parts) => EmitSignal(SignalName.Sliced, parts.Count);
        live.Restored += _ => EmitSignal(SignalName.Restored);
        Physics.SyncTransforms();
    }

    // (What it is fixed to may enter the scene after it.)
    void Fix(BreakableObject live)
    {
        if (FixedTo is not { } to || to == this) return;
        if (to.Live) live.fixedTo = to.Live;
        else to.Connect(Node.SignalName.Ready, Callable.From(() => { if (live && to.Live) live.fixedTo = to.Live; }), (uint)ConnectFlags.OneShot);
    }

    // Gives a breakable object all that was set here: in play, and for a look at its pieces in the editor.
    void Prepare(BreakableObject live, ObjectBody body)
    {
        HandOver(live);
        live.material = (Matter ?? RuptureMatter.Concrete).Named();
        live.inside = UnityEngine.Material.Of(Inside ?? UsualLooks.Broken);
        live.cutTogether = body.Others;
        Place(live, body);
        body.Marks(this, live);
        GiveReadyMade(live, body);
    }

    // Where the focus and the region are is said from this node, and the object counts from its first mesh.
    void Place(BreakableObject live, ObjectBody body)
    {
        var asked = Asks<BreakableObject>();
        live.focus = body.Within(asked.focus);
        live.breakRegion = body.Within(asked.breakRegion);
    }

    /// <inheritdoc />
    private protected override void Adapt(MonoBehaviour to) { if (Body is { } body) Place((BreakableObject)to, body); }

    /// <inheritdoc />
    private protected override MonoBehaviour Read => Asked;

    /// <summary>A stand-in of it that is never in play, for its pieces to be looked at. The caller takes it away again.</summary>
    /// <returns>It, or null when there is no mesh under it.</returns>
    internal BreakableObject Sample()
    {
        if (ObjectBody.Of(this) is not { } body) return null;
        var sample = body.Stand(false).AddComponent<BreakableObject>();
        Prepare(sample, body);
        return sample;
    }

    /// <summary>A number that is another once anything is changed that its pieces hang on.</summary>
    internal int Look() => System.HashCode.Combine(Edits, Matter, Inside, Bricks?.Layout(), ObjectBody.Look(this));

    private protected override bool IsCarried => Moves && !IsBroken;

    private protected override string WithoutMesh => "It has no mesh, so there is nothing to break. Put a MeshInstance3D under it.";

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (Live is { } live)
        {
            live.Restore();     // (its pieces go with it)
            foreach (var version in live.brokenVersions) UnityEngine.Object.Destroy(version);
        }

        base._ExitTree();
    }
}
