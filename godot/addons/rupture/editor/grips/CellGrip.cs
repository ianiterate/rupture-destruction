#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>The cell a honeycomb is counted from, on both faces of the object. Dragging a corner of it moves them all.</summary>
sealed class CellGrip : ObjectGrip
{
    static readonly StringName offset = Settings.NameOf(nameof(FractureSettings.offset));

    /// <inheritdoc />
    internal override Color Colour => new(0.15f, 0.65f, 1f);    // (not the orange of the cracks it lies among)

    /// <inheritdoc />
    internal override bool IsFor(RuptureObject one) => one.Asks<BreakableObject>().ownStyle && one.PatternInUse.SizedByCell && ObjectBody.Of(one) != null;

    // The honeycomb is laid at real size in the space of the mesh: that space, seen from the object, and the cell on one of its faces.
    static (Transform3D place, UnityEngine.Vector3 axis, UnityEngine.Vector3[] corners) Cell(RuptureObject one, float face)
    {
        var mesh = ObjectBody.Of(one).Meshes[0];
        var place = one.GlobalTransform.AffineInverse() * new Transform3D(mesh.GlobalBasis.Orthonormalized(), mesh.GlobalPosition);
        var (bounds, settings) = ObjectWords.Cells(one, mesh);
        UnityEngine.Vector3 axis = settings.AxisVector, middle = settings.offset;
        middle += axis * (UnityEngine.Vector3.Dot(bounds.center + bounds.extents * face, axis) - UnityEngine.Vector3.Dot(middle, axis));
        return (place, axis, Fracture.HexagonAt(middle, Fracture.HexagonSide(bounds, settings), settings));
    }

    /// <inheritdoc />
    internal override void Draw(RuptureObject one, ToolOutline lines)
    {
        foreach (float face in new[] { -1f, 1f })
        {
            var (place, _, corners) = Cell(one, face);
            for (int i = 0; i < corners.Length; i++) lines.Line(place * corners[i].G, place * corners[(i + 1) % corners.Length].G);
        }
    }

    /// <inheritdoc />
    internal override Vector3[] Points(RuptureObject one)
    {
        var (low, high) = (Cell(one, -1f), Cell(one, 1f));
        return new[] { low.place * low.corners[1].G, high.place * high.corners[1].G };
    }

    /// <inheritdoc />
    internal override StringName Setting(int point) => offset;

    // (It slides over the face: along the way the cells run, moving does nothing.)
    /// <inheritdoc />
    internal override Variant Drag(RuptureObject one, int point, Sight sight)
    {
        var (place, axis, corners) = Cell(one, point == 0 ? -1f : 1f);
        var by = sight.In(place).Meets(corners[1].G, axis.G) - corners[1].G;
        return one.Asks<BreakableObject>().style.offset.G + by - axis.G * by.Dot(axis.G);
    }
}
#endif
