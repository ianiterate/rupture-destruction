#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>A setting of a <see cref="RuptureObject"/> that is set by dragging in the 3D view, and what is drawn of it there. All in the object's own space.</summary>
abstract class ObjectGrip
{
    /// <summary>The colour it is drawn in.</summary>
    internal abstract Color Colour { get; }

    /// <summary>Whether it does something as the object is set.</summary>
    internal abstract bool IsFor(RuptureObject one);

    /// <summary>Draws it.</summary>
    internal abstract void Draw(RuptureObject one, ToolOutline lines);

    /// <summary>The points it is held by.</summary>
    internal abstract Vector3[] Points(RuptureObject one);

    /// <summary>The setting that one of its points changes.</summary>
    internal abstract StringName Setting(int point);

    /// <summary>What that setting is once a point is dragged under the mouse.</summary>
    internal abstract Variant Drag(RuptureObject one, int point, Sight sight);

    /// <summary>The box round what is cut; an empty one if there is no mesh.</summary>
    private protected static Aabb Extent(RuptureObject one)
        => ObjectBody.Of(one) is { } body ? body.Frame.AffineInverse() * body.Meshes[0].Mesh.GetAabb() : default;
}
#endif
