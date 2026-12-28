#if TOOLS
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>The point the cracks gather round, and how far that reaches; for a web, its centre.</summary>
sealed class FocusGrip : ObjectGrip
{
    static readonly StringName focus = Settings.NameOf(nameof(BreakableObject.focus)), size = Settings.NameOf(nameof(BreakableObject.focusSize));

    /// <inheritdoc />
    internal override Color Colour => new(1f, 0.55f, 0.1f);

    // (Glass made of its matter's own web breaks where it is struck: there is nothing to set.)
    /// <inheritdoc />
    internal override bool IsFor(RuptureObject one)
    {
        var set = one.Asks<BreakableObject>();
        return IsWeb(one) || (set.focusStrength > 0f && set.cutAhead && PatternRules.UsesCrowding(one.PatternInUse.pattern));
    }

    static bool IsWeb(RuptureObject one) => one.Asks<BreakableObject>().ownStyle && one.PatternInUse.pattern == FracturePattern.Radial;

    static Vector3 At(RuptureObject one) => one.Asks<BreakableObject>().focus.G;

    static float Whole(RuptureObject one) => Mathf.Max(0.01f, Extent(one).Size.Length() * 0.5f);

    static float Reach(RuptureObject one) => Whole(one) * one.Asks<BreakableObject>().focusSize;

    /// <inheritdoc />
    internal override void Draw(RuptureObject one, ToolOutline lines)
    {
        float cross = Whole(one) * 0.05f;
        foreach (var way in new[] { Vector3.Right, Vector3.Up, Vector3.Back }) lines.Line(At(one) - way * cross, At(one) + way * cross);
        if (!IsWeb(one)) lines.Sphere(At(one), Reach(one));
    }

    /// <inheritdoc />
    internal override Vector3[] Points(RuptureObject one) => IsWeb(one) ? new[] { At(one) } : new[] { At(one), At(one) + Vector3.Right * Reach(one) };

    /// <inheritdoc />
    internal override StringName Setting(int point) => point == 0 ? focus : size;

    // (Along the plane that faces the camera: turn the view to move it the other way.)
    /// <inheritdoc />
    internal override Variant Drag(RuptureObject one, int point, Sight sight)
        => point == 0 ? sight.Meets(At(one), sight.Ahead) : Mathf.Clamp(sight.Along(At(one), Vector3.Right) / Whole(one), 0.01f, 1f);
}
#endif
