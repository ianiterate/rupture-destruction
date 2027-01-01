using System.Collections.Generic;

namespace Rupture;

/// <summary>What the shared code calls things in the texts beside its settings, and what they are called in Godot.</summary>
static class GodotWords
{
    static readonly (string there, string here)[] all =
    {
        ("forward (blue) axis", "forward (-Z) axis"),
        ("On for one added in the Editor. Off:", "Off until you turn it on. Without it:"),
        ("On for a new building, off for one you had already and for one that a script makes.", "On for a building made with Rupture > A Building, off for one you had already, one from Add Node and one that a script makes."),
        ("(RuptureDust, RuptureDebris)", "(RuptureDustCloud, RuptureSmallDebris)"),
        ("RuptureDebris", "RuptureSmallDebris"),
        ("Rupture Heater", "RuptureFlame"),
        ("Rupture Projectiles", "bodies with a RuptureStriker"),
        ("Rupture World", "RuptureRepeat"),
        ("in the scene view", "in the 3D view"),
        ("one mesh and one collider per ground cell", "one mesh and one solid shape for each cell of the ground"),
        ("in the activator's own space (Z is its forward)", "as the node is turned: its forward is -Z"),
        ("Only things with this tag are", "Only nodes in this group are"),
        ("WebGL, iOS and Android, where it counts in place of Max Bodies: a web build has one thread for the physics and for the drawing", "iOS and Android, where it counts in place of Max Bodies: a phone has little to spare"),
        (" Lower it for a web build, where each loose part's draws cost the most.", ""),
        ("and so is a mesh that carries more than the baker writes; below Merge On Gpu the Inspector says", "and so is what has a shader of your own; below this setting the inspector says"),
        (" Where the processor places the pieces (WebGL, or Merge On Gpu off) it does so for the small ones, and the few with many corners are drawn by themselves.", ""),
        ("Set the Animator's Culling Mode to Always Animate, or the bones stop when the mesh is no longer drawn", "The animation has to go on while the mesh is not drawn"),
    };

    static readonly Dictionary<string, string> said = new();

    /// <summary>A text of the shared code, in Godot's words.</summary>
    /// <param name="text">It.</param>
    internal static string Of(string text)
    {
        if (text == null) return null;
        if (said.TryGetValue(text, out string known)) return known;
        string says = text;
        foreach (var (there, here) in all) says = says.Replace(there, here);
        return said[text] = says;
    }
}
