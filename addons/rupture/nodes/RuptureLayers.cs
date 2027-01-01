using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture;

/// <summary>
/// A wall in layers: tiles on plaster on brick, or any others. Put the wall's MeshInstance3D under it, closed and with thickness, and list its layers
/// from the front to the back. As the scene starts the wall is parted into them, each a <see cref="RuptureObject"/> of its own: a light blow takes off
/// tiles and shows the plaster, a harder one goes through to the brick, and where the brick is gone what was fixed to it falls. For walls, floors and
/// ceilings that stand still. The wall is parted through its thinnest side.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureLayers : Node3D
{
    readonly List<RuptureObject> parts = new();

    /// <summary>Its layers, from the front to the back. Empty: tiles, plaster and brick.</summary>
    [Export] public Godot.Collections.Array<RuptureWallLayer> Layers { get; set; } = new();

    /// <summary>The front is the side of the wall's mesh that faces the lower numbers of its thinnest axis: for a wall that is thin along Z, its -Z side. On: the other side, so the first layer goes there.</summary>
    [Export] public bool OtherSide { get; set; }

    /// <summary>Its layers as they stand in the scene, from the front to the back. Empty until the scene starts.</summary>
    public Godot.Collections.Array<RuptureObject> Parts => new(parts);

    /// <summary>Whether every layer is cut, so that a blow breaks it with no pause.</summary>
    public bool IsReady => parts.TrueForAll(part => part.IsReady);

    /// <summary>Puts every layer back whole.</summary>
    public void Restore() { foreach (var part in parts) part.Restore(); }

    /// <summary>The usual three: tiles on plaster on brick.</summary>
    /// <returns>New ones each time, to change as you like.</returns>
    public static Godot.Collections.Array<RuptureWallLayer> Usual() => new()
    {
        new RuptureWallLayer { ResourceName = "Tiles", Thickness = 0.01f, Toughness = 0.5f },
        new RuptureWallLayer { ResourceName = "Plaster", Thickness = 0.02f, Toughness = 0.3f },
        new RuptureWallLayer { ResourceName = "Brick", Thickness = 0f, Pieces = 400, Matter = RuptureMatter.Preset("brick") },
    };

    /// <summary>The wall: the mesh under it.</summary>
    internal MeshInstance3D Wall => ObjectBody.Of(this)?.Meshes[0];

    /// <inheritdoc />
    public override string[] _GetConfigurationWarnings() => RuptureChecker.About(this);

    /// <inheritdoc />
    public override void _Notification(int what) { if (what == NotificationChildOrderChanged && Godot.Engine.IsEditorHint() && IsInsideTree()) UpdateConfigurationWarnings(); }

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint() || parts.Count > 0) return;
        if (Wall is not { } wall) { GD.PushWarning($"{Name}: it has no mesh, so there is nothing to part. Put a MeshInstance3D under it."); return; }
        Part(wall, Layers.Count > 0 ? Layers : Usual());
    }

    void Part(MeshInstance3D wall, Godot.Collections.Array<RuptureWallLayer> layers)
    {
        var place = ObjectBody.Seen(wall, this);
        var size = (GlobalTransform * place).Basis.Scale;
        var cut = new LayerCut(UnityEngine.MeshReader.Read(wall.Mesh, wall.Name), UnityEngine.Vector3.From(size), OtherSide, layers.Select(layer => layer.Thickness).ToList());
        if (cut.Sides >= cut.Across) GD.PushWarning($"{Name}: its layers are {cut.Sides:0.000} m thick together and the wall only {cut.Across:0.000} m, so not all of them fit.");
        var real = GlobalTransform * place;
        var stands = GlobalTransform.AffineInverse() * new Transform3D(real.Basis.Orthonormalized(), real.Origin);
        foreach (var (layer, part) in cut.Cut())
        {
            var made = Make(layers[layer], cut.ArraysOf(part, layers[layer].Surface != null), wall);
            made.Transform = stands;
            parts.Add(made);
        }

        int core = Mathf.Min(cut.Core, parts.Count - 1);
        for (int i = 0; i < parts.Count; i++) if (i != core) parts[i].FixedTo = parts[LayerCut.BackingOf(i, core)];
        wall.Visible = false;
        foreach (var child in wall.GetChildren()) if (child is CollisionObject3D solid) { solid.CollisionLayer = 0; solid.CollisionMask = 0; }
        foreach (var part in parts) AddChild(part);
    }

    static RuptureObject Make(RuptureWallLayer layer, MeshSlicer.Part.Arrays arrays, MeshInstance3D wall)
    {
        string name = layer.ResourceName.Length > 0 ? layer.ResourceName : "Layer";
        var inside = layer.Inside ?? layer.Surface;
        var looks = new UnityEngine.Material[arrays.SubMeshes];
        for (int sub = 0; sub < looks.Length; sub++)
        {
            var worn = wall.GetActiveMaterial(Mathf.Min(arrays.layers != null ? arrays.layers[sub].material : 0, wall.Mesh.GetSurfaceCount() - 1)) ?? UsualLooks.Plain;
            looks[sub] = UnityEngine.Material.Of(layer.Surface ?? (arrays.IsInside(sub) ? inside ?? UsualLooks.Broken : worn));
        }

        var made = new RuptureObject { Name = name, Matter = layer.Matter, Inside = inside, Bricks = layer.Joints };
        made.AddChild(new MeshInstance3D { Name = "Look", Mesh = UnityEngine.MeshMaker.Whole(arrays.ToMesh(name), looks), CastShadow = wall.CastShadow, Layers = wall.Layers });
        made.Set("pieces", layer.Pieces);
        made.Set("toughness", layer.Toughness);
        made.Set("loose_bricks_fall", true);
        if (layer.Joints == null && (layer.Matter ?? RuptureMatter.Concrete).Named().behaviour != BreakBehaviour.Masonry) return made;
        made.Set("own_style", true);
        made.Set("pattern", (int)FracturePattern.Bricks);
        return made;
    }
}
