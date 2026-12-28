using System.Collections.Generic;
using Godot;
using Rupture.Editor;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A field: a zone that acts on everything inside it. Pick its shape, how it fades to its edge, when it acts and what it does.
/// Each effect is a number, and 0 is off. Fields in one place add up.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureZone : RuptureTool
{
    readonly List<GameObject> points = new();   // of its path, in play
    readonly List<Godot.Vector3> drawn = new(); // the same as the editor last drew them, in the node's own space

    /// <summary>Initializes a new instance of the <see cref="RuptureZone"/> class.</summary>
    public RuptureZone() : base(new RuptureField()) { }

    RuptureField Field => Component as RuptureField;

    /// <summary>Whether it acts now.</summary>
    public bool Acting => Field && Field.Acting;

    /// <summary>How many loose bodies it moved in the last physics step.</summary>
    public int Moving => Field ? Field.Moving : 0;

    /// <summary>Has it act, after its delay. One that acts already begins anew.</summary>
    public void Fire() { if (Field) Field.Fire(); }

    /// <summary>Has it stop.</summary>
    public void Stop() { if (Field) Field.Stop(); }

    /// <summary>How strongly it acts on a place in this physics step: 1 is all of what it is set to, 0 nothing.</summary>
    /// <param name="at">The place, in the scene.</param>
    public float StrengthAt(Godot.Vector3 at) => Field ? Field.StrengthAt(UnityEngine.Vector3.From(at)) : 0f;

    /// <summary>How the ground speeds up at a place in this physics step, m/s2, with all zones that shake there: for a game's own camera, lamps or sounds.</summary>
    /// <param name="at">The place, in the scene.</param>
    /// <returns>Level, and zero where nothing shakes.</returns>
    public static Godot.Vector3 ShakingAt(Godot.Vector3 at) => RuptureField.ShakingAt(UnityEngine.Vector3.From(at)).G;

    /// <summary>The damage it does at a place in this physics step, J for every cubic metre there: for a game's own things, which add it up and break when it is more than they can take.</summary>
    /// <param name="at">The place, in the scene.</param>
    public float DamageAt(Godot.Vector3 at) => Field ? Field.DamageAt(UnityEngine.Vector3.From(at)) : 0f;

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureField>();

    private protected override void Prepare() => CarryPoints();

    /// <inheritdoc />
    private protected override bool Applies(string setting, bool within) => FieldRules.Shows(setting, Asks<RuptureField>());

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (Component) CarryPoints();
    }

    float shownAt = -1f;

    /// <summary>How long after its beginning the editor shows it, s: how far its wave has come by then. Below zero: it is not shown.</summary>
    internal float ShownAt { get => shownAt; set { shownAt = value; UpdateGizmos(); } }

    /// <summary>How many points its path has.</summary>
    internal int PathPoints
    {
        get
        {
            int count = 0;
            foreach (var node in GetChildren()) if (node is Node3D) count++;
            return count;
        }
    }

    /// <summary>Whether a building that is baked comes into it at all, however long it acts.</summary>
    internal bool ReachesEver(RuptureBuilding building)
    {
        if (building.Structure?.Read() is not { } baked) return false;
        var sample = SampleField();
        var stands = new GameObject(building.Name);
        building.Place(stands.transform);
        bool reaches = sample.ReachesEver(baked.bounds, stands.transform);
        UnityEngine.Object.DestroyImmediate(stands);
        UnityEngine.Object.DestroyImmediate(sample.gameObject);
        return reaches;
    }

    /// <summary>A stand-in of it with the points of its path, that is never in play. The caller takes it away again.</summary>
    internal RuptureField SampleField()
    {
        var sample = (RuptureField)Sample();
        foreach (var node in GetChildren())
        {
            if (node is not Node3D point) continue;
            var at = new GameObject(point.Name).transform;
            at.SetParent(sample.transform, false);
            at.position = UnityEngine.Vector3.From(ObjectBody.InScene(point).Origin);
        }

        return sample;
    }

    // The points of a path are the nodes under this one: in play each has an object that goes where it goes.
    void CarryPoints()
    {
        if (Field.shape != FieldShape.Path) return;
        int n = 0;
        foreach (var node in GetChildren())
        {
            if (node is not Node3D point) continue;
            if (n == points.Count)
            {
                points.Add(new GameObject(point.Name));
                points[n].transform.SetParent(Component.transform, false);
            }

            points[n++].transform.position = UnityEngine.Vector3.From(point.GlobalPosition);
        }

        for (int i = points.Count - 1; i >= n; i--)
        {
            points[i].transform.SetParent(null, false);
            UnityEngine.Object.Destroy(points[i]);
            points.RemoveAt(i);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        base._ExitTree();
        points.Clear();     // (they went with the object they hung under)
    }

    // (In the editor: a point that is moved does not tell the node it hangs under.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!Godot.Engine.IsEditorHint()) { SetProcess(false); return; }
        if (((RuptureField)Asked).shape == FieldShape.Path && !AsDrawn()) UpdateGizmos();
    }

    bool AsDrawn()
    {
        int n = 0;
        foreach (var node in GetChildren())
            if (node is Node3D point && (n == drawn.Count || !drawn[n++].IsEqualApprox(point.Position))) return false;
        return n == drawn.Count;
    }

    private protected override void Draw(ToolOutline lines)
    {
        var field = (RuptureField)Asked;
        Godot.Vector3 right = Godot.Vector3.Right * field.radius, back = Godot.Vector3.Back * field.radius;
        switch (field.shape)
        {
            case FieldShape.Box:
                lines.Box(field.size.G.Abs());
                lines.Arrow(System.MathF.Abs(field.size.z) * 0.5f);
                break;
            case FieldShape.Column:
                var up = Godot.Vector3.Up * field.height;
                for (int ring = 0; ring < 3; ring++) lines.Circle(up * (ring * 0.5f), right, back);
                foreach (var side in new[] { right, -right, back, -back }) lines.Line(side, side + up);
                break;
            case FieldShape.Plane:      // (without end sideways: it is drawn as wide as it is deep)
                lines.Box(new Godot.Vector3(field.radius, field.radius, field.radius), -back * 0.5f);
                lines.Arrow(field.radius);
                break;
            case FieldShape.Path: DrawPath(lines, field.radius); break;
            default: lines.Sphere(Godot.Vector3.Zero, field.radius); break;
        }

        if (shownAt >= 0f && field.waveSpeed > 0f) DrawFront(lines, field, shownAt * field.waveSpeed);
    }

    // How far its wave has come. (Along a path: the ball that it is in.)
    void DrawFront(ToolOutline lines, RuptureField field, float way)
    {
        Godot.Vector3 right = Godot.Vector3.Right, back = Godot.Vector3.Back;
        switch (field.shape)
        {
            case FieldShape.Box:
                var size = field.size.G.Abs();
                if (way <= size.Z) lines.Box(new Godot.Vector3(size.X, size.Y, 0f), back * (size.Z * 0.5f - way));
                break;
            case FieldShape.Plane:
                if (way <= field.radius) lines.Box(new Godot.Vector3(field.radius, field.radius, 0f), -back * way);
                break;
            case FieldShape.Column:
                if (way <= field.radius) for (int ring = 0; ring < 3; ring++) lines.Circle(Godot.Vector3.Up * (field.height * ring * 0.5f), right * way, back * way);
                break;
            case FieldShape.Path:
                for (int i = 1; i < drawn.Count; way -= (drawn[i] - drawn[i - 1]).Length(), i++)
                    if (way >= 0f && way <= (drawn[i] - drawn[i - 1]).Length()) lines.Sphere(drawn[i - 1].MoveToward(drawn[i], way) * lines.per, field.radius);
                break;
            default:
                if (way <= field.radius) lines.Sphere(Godot.Vector3.Zero, way);
                break;
        }
    }

    void DrawPath(ToolOutline lines, float radius)
    {
        drawn.Clear();
        foreach (var node in GetChildren())
        {
            if (node is not Node3D point) continue;
            var at = point.Position * lines.per;    // (the outline is in metres, and a point goes with the scale of its node)
            if (drawn.Count > 0) lines.Line(drawn[^1] * lines.per, at);
            lines.Sphere(at, radius, true);
            drawn.Add(point.Position);
        }
    }
}
