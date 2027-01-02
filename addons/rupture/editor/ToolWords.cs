#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>What the inspector says each of Rupture's tools is for, as long as the game does not run.</summary>
static class ToolWords
{
    /// <summary>In a sentence or two: what a node does and what it needs. Empty for one that has a panel of its own to say it.</summary>
    /// <param name="node">One of Rupture's nodes.</param>
    internal static string Of(Node node) => node switch
    {
        RuptureCharge charge => $"Goes off when Explode is called, or by itself with Explode At Start. It breaks what is within {charge.Radius:0.0} m: the ball in the 3D view.",
        RuptureStriker => "Under a RigidBody3D: that body breaks what it runs into, the more the heavier and faster it is. Tick Vehicle for something that is driven into buildings.",
        RuptureSaw => "Cuts what it passes through, along the plane drawn in the 3D view. Move it by hand, with an animation, or under a machine.",
        RuptureCarver => "Cuts the shape of the mesh under it out of every RuptureObject it reaches, when Cut is called or by itself with Cut At Start.",
        RuptureTouch => "Breaks what its ball reaches, again and again while it moves: move it along the path that should come down.",
        RuptureWindBox => "It blows along the arrow in its box, and moves only what is loose: what stands stays.",
        RuptureTwister => "It moves only what is loose: stand it where rubble will lie, or move it through some.",
        RuptureFoundationBox => "What lies in this box is held up for good, of every object it reaches into, also one it was not meant for. An object with a piece in it no longer stands on its base. Bake a RuptureBuilding again after moving it.",
        RuptureDecoration => "Decoration goes with the piece it is a child of, else with the nearest one. It weighs and holds nothing. Bake a building again after changing it.",
        RuptureReplay => "While the game runs: Record, break something, Stop, then Rewind or Play. For a killcam, switch on Record At Start and Keep Last, and Play when it is needed.",
        RuptureDustCloud => "One in a scene is enough: it gives off dust for every break and blast.",
        RuptureSounds => "One in a scene is enough: it plays for every break, strike and blast.",
        RuptureWatcher => "Its signals tell of every break, strike and blast in the scene.",
        RuptureSmallDebris => "One in a scene is enough. Without it the usual numbers hold.",
        RuptureLimits => "One in a scene is enough. Without it the usual limits hold.",
        RuptureRepeat => "The same blows give the same collapse, round after round. RestoreAll begins a new round in a new physics world: ask GetWorld3D again for what you keep of it, when Round Began tells you to.",
        _ => "",
    };
}
#endif
