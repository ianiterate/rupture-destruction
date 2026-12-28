#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>The box that breaks, held by the middle of each of its sides.</summary>
sealed class RegionGrip : ObjectGrip
{
    const float Least = 0.01f;      // m: it is never thinner

    static readonly StringName region = Settings.NameOf(nameof(BreakableObject.breakRegion));

    /// <inheritdoc />
    internal override Color Colour => new(1f, 0.35f, 0.2f);

    /// <inheritdoc />
    internal override bool IsFor(RuptureObject one) => one.Asks<BreakableObject>().useBreakRegion;

    static Aabb Box(RuptureObject one)
    {
        var box = one.Asks<BreakableObject>().breakRegion;
        return new Aabb(box.min.G, box.size.G);
    }

    /// <inheritdoc />
    internal override void Draw(RuptureObject one, ToolOutline lines) => lines.Box(Box(one).Size, Box(one).GetCenter());

    // (Side by side for each axis: the low one, then the high one.)
    /// <inheritdoc />
    internal override Vector3[] Points(RuptureObject one)
    {
        var box = Box(one);
        var points = new Vector3[6];
        for (int i = 0; i < 6; i++)
        {
            points[i] = box.GetCenter();
            points[i][i / 2] = i % 2 == 0 ? box.Position[i / 2] : box.End[i / 2];
        }

        return points;
    }

    /// <inheritdoc />
    internal override StringName Setting(int point) => region;

    /// <inheritdoc />
    internal override Variant Drag(RuptureObject one, int point, Sight sight)
    {
        var box = Box(one);
        int axis = point / 2;
        var way = Vector3.Zero;
        way[axis] = 1f;
        float to = box.GetCenter()[axis] + sight.Along(box.GetCenter(), way);
        Vector3 low = box.Position, high = box.End;
        if (point % 2 == 0) low[axis] = Mathf.Min(to, high[axis] - Least);
        else high[axis] = Mathf.Max(to, low[axis] + Least);
        return new Aabb(low, high - low);
    }
}
#endif
