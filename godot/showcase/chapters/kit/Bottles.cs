using System;
using Godot;

namespace Rupture.Showcase;

/// <summary>Bottles of coloured glass, to stand in a row.</summary>
static class Bottles
{
    static readonly Color[] colours = [new("3f7d4a"), new("8a5a22"), new("b9d6d2"), new("2f5f86"), new("3f7d4a"), new("b9d6d2"), new("8a5a22")];

    /// <summary>How many there are in a row.</summary>
    internal static int InARow => colours.Length;

    /// <summary>One of them.</summary>
    /// <param name="which">Which of the row, from 0.</param>
    /// <param name="pieces">How many pieces it breaks into.</param>
    /// <param name="size">1 for a large one.</param>
    /// <param name="around">How many sides it has.</param>
    internal static RuptureObject One(int which, int pieces, float size = 1f, int around = 48)
    {
        var made = Stock.Breaks("glass", null, ("pieces", pieces), ("hold_together", false), ("seed", which + 1), ("open_speed", 1.2f));
        var look = HallLooks.Tinted(colours[which]);
        (made.Moves, made.Inside) = (true, look);
        made.AddChild(Stock.Turned(Array.ConvertAll(Stock.Bottle, one => new Vector3(one.X * size, one.Y * size, one.Z)), look, around));
        return made;
    }
}
