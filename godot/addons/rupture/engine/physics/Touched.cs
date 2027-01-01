using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>
/// What a shape touches where it is, asked of the engine. The answer comes as a list of dictionaries, and every one that is left for the
/// garbage collector to clear away holds up a later frame: hundreds a second did for 5 to 10 ms. So all of it is let go of here, at once.
/// </summary>
static class Touched
{
    /// <summary>The names of what an answer has in it. (Made once: one made for each look at an answer is left behind too.)</summary>
    internal static readonly Variant Body = "rid", Shape = "shape", Point = "position", RestPoint = "point", Normal = "normal";

    static readonly List<Collider> found = new();

    /// <summary>The colliders it touches, in the engine's order. (The list is filled anew by the next question.)</summary>
    /// <param name="ask">The shape, where it is, and what counts.</param>
    /// <param name="most">No more than this many are looked for.</param>
    internal static List<Collider> By(PhysicsShapeQueryParameters3D ask, int most)
    {
        found.Clear();
        var all = Physics.Direct.IntersectShape(ask, most);
        // (Only the list under a list of one kind can be let go of.)
        using var under = new Still<Godot.Collections.Array>((Godot.Collections.Array)all);
        int count = all.Count;
        for (int i = 0; i < count; i++)
        {
            using var hit = new Still<Godot.Collections.Dictionary>(all[i]);
            if (Adopted.Shape(hit.It[Body].AsRid(), hit.It[Shape].AsInt32()) is { } with) found.Add(with);
        }

        return found;
    }

    /// <summary>Asks for no shape of this body itself.</summary>
    /// <param name="ask">The question.</param>
    /// <param name="body">The body.</param>
    internal static void LeaveOut(PhysicsShapeQueryParameters3D ask, Rid body)
    {
        var one = new Godot.Collections.Array<Rid> { body };
        using var under = new Still<Godot.Collections.Array>((Godot.Collections.Array)one);
        ask.Exclude = one;
    }
}
