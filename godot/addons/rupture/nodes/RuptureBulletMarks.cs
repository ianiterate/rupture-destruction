using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Bullet marks: concrete chips, brick crumbles, timber splinters, steel is pierced, glass gets a hole in a web. A striker as small as a
/// bullet leaves one by itself on what it hits and does not break; a gun of your own that works with rays leaves one with a single call,
/// <see cref="Leave(Godot.Collections.Dictionary)"/>. A mark lies on the surface itself, round corners, and stays on its piece when that breaks off and falls. The node
/// is needed only to change the settings.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureBulletMarks : RuptureTool
{
    const float Bullet = 0.012f;    // m

    /// <summary>Initializes a new instance of the <see cref="RuptureBulletMarks"/> class.</summary>
    public RuptureBulletMarks() : base(new RuptureMarks()) { }

    /// <summary>A sheet of marks of your own, laid out as Rupture's (addons/rupture/looks/marks.png): its colour, in which half grey changes nothing. Import it without sRGB. Empty: Rupture's.</summary>
    [ExportGroup("Marks")]
    [Export] public Texture2D Sheet { get; set; }

    /// <summary>The normal map of that sheet: the hollows in it. Empty: Rupture's.</summary>
    [Export] public Texture2D Hollows { get; set; }

    /// <summary>How deep its hollows look.</summary>
    [Export(PropertyHint.Range, "0,2,0.01")] public float Depth { get; set; } = 1f;

    /// <summary>How many marks there are in the scene.</summary>
    public static int Count => RuptureMarks.Count;

    /// <summary>Takes all marks away. (Putting a building or an object back whole takes away its own.)</summary>
    public static void Clear() => RuptureMarks.Clear();

    /// <summary>Leaves the mark of a rifle bullet where a ray hit.</summary>
    /// <param name="hit">What intersect_ray of the physics space gave back.</param>
    /// <returns>False if nothing was left: the ray hit nothing that bears a mark.</returns>
    public static bool Leave(Godot.Collections.Dictionary hit) => Leave(hit, Bullet);

    /// <summary>Leaves a bullet mark where a ray hit.</summary>
    /// <param name="hit">What intersect_ray of the physics space gave back.</param>
    /// <param name="calibre">How thick the bullet is, m. The mark is several times as wide, as its material has it.</param>
    /// <returns>False if nothing was left.</returns>
    public static bool Leave(Godot.Collections.Dictionary hit, float calibre) => Leave(hit, calibre, MarkLook.Usual);

    /// <summary>Leaves a bullet mark of a given look where a ray hit.</summary>
    /// <param name="hit">What intersect_ray of the physics space gave back.</param>
    /// <param name="calibre">How thick the bullet is, m.</param>
    /// <param name="look">What it looks like. Usual: as the material that was hit has it.</param>
    /// <returns>False if nothing was left.</returns>
    public static bool Leave(Godot.Collections.Dictionary hit, float calibre, MarkLook look)
    {
        if (hit is null || !hit.TryGetValue("rid", out var body)) return false;
        var node = hit["collider"].AsGodotObject() as Node3D;
        if (node is Area3D) return false;
        if (node != null) RuptureLoop.Need(node);
        var on = Adopted.Shape(body.AsRid(), hit["shape"].AsInt32());
        if (!on) return false;
        return RuptureMarks.Leave(on, UnityEngine.Vector3.From(hit["position"].AsVector3()), UnityEngine.Vector3.From(hit["normal"].AsVector3()), calibre, look);
    }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureMarks>();

    private protected override void Prepare()
    {
        if (Sheet == null && Hollows == null) return;
        var own = new ShaderMaterial { Shader = Looks.Shader("marks") };
        own.SetShaderParameter("sheet", Sheet);
        own.SetShaderParameter("hollows", Hollows);
        own.SetShaderParameter("depth", Depth);
        ((RuptureMarks)Component).sheet = new UnityEngine.Material("Marks of its own", own);
    }
}
