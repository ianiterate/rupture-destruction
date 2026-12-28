using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// The base of Rupture's tools: a node that holds one of Rupture's own components, shows its settings in the inspector and
/// carries it along. Its forward axis is Godot's, -Z.
/// </summary>
[Tool]
public abstract partial class RuptureTool : RuptureNode
{
    GameObject held;
    bool on = true;

    /// <summary>Whether it works. Switched off, it does nothing until it is switched on again.</summary>
    [Export] public bool Enabled { get => on; set { on = value; if (Component) Component.enabled = value; } }

    private protected RuptureTool(MonoBehaviour asked) : this(asked, Settings.Of(asked.GetType())) { }

    private protected RuptureTool(MonoBehaviour asked, Settings settings) : base(asked, settings) { }

    private protected abstract MonoBehaviour AddTo(GameObject host);

    /// <inheritdoc />
    private protected override MonoBehaviour Read => Asked;

    /// <summary>A place or a direction as the node is turned, whose forward is -Z, for the component, which looks along +Z.</summary>
    /// <param name="own">It, as it was set.</param>
    private protected static UnityEngine.Vector3 Turned(UnityEngine.Vector3 own) => new(-own.x, own.y, -own.z);

    /// <summary>What the tool still has to set on its component before that wakes.</summary>
    private protected virtual void Prepare() { }

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint()) { SetNotifyTransform(true); return; }
        RuptureLoop.Need(this);
        ProcessPhysicsPriority = RuptureLoop.BeforeItsStep;
        held = new GameObject(Name);
        Carry();
        Loop.Hold();
        Component = AddTo(held);
        HandOver();
        Component.enabled = on;
        Prepare();
        Loop.Release();
    }

    /// <summary>A stand-in of its component where the node is now, that is never in play. The caller takes it away again.</summary>
    internal MonoBehaviour Sample()
    {
        var sample = new GameObject(Name);
        sample.SetActive(false);
        Carry(sample);
        var one = AddTo(sample);
        HandOver(one);
        one.enabled = on;
        return one;
    }

    /// <summary>Takes its component to where the node is.</summary>
    private protected void Carry() => Carry(held);

    void Carry(GameObject held)
    {
        var at = ObjectBody.InScene(this);
        held.transform.SetPositionAndRotation(UnityEngine.Vector3.From(at.Origin), UnityEngine.Quaternion.From(at.Basis.GetRotationQuaternion() * new Godot.Quaternion(Godot.Vector3.Up, System.MathF.PI)));
        var size = at.Basis.Scale.Abs();
        held.transform.localScale = new UnityEngine.Vector3(size.X, size.Y, size.Z);
    }

    /// <summary>What it reaches, drawn by the editor, in metres; nothing for a tool that has no place.</summary>
    private protected virtual void Draw(ToolOutline lines) { }

    internal ToolOutline Outline()
    {
        var lines = new ToolOutline { per = GlobalBasis.Scale.Abs().Max(Godot.Vector3.One * 1e-3f) };
        Draw(lines);
        return lines;
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationTransformChanged && Godot.Engine.IsEditorHint()) UpdateGizmos();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) { if (held) Carry(); }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (held) UnityEngine.Object.Destroy(held);
        held = null; Component = null;
        RequestReady();     // (put in the scene again, it begins anew)
    }

    /// <inheritdoc />
    private protected override void Changed() { if (Godot.Engine.IsEditorHint() && IsInsideTree()) UpdateGizmos(); }
}
