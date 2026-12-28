namespace Rupture;

/// <summary>All debris in one draw, as Unity can with a shader of its own. Not in Godot yet: it always says no, and DebrisBatches draws it.</summary>
abstract class DebrisOneCall
{
    private protected DebrisOneCall() { }

    internal static IDebrisDrawing TryMake(DebrisShapes shapes, int most) => null;
}
