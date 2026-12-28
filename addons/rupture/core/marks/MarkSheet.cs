// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The sheet the marks are drawn from: 4 by 4 pictures. From below, three each of chipped, crumbled, splintered and pierced, and beside them the four stars.</summary>
    static class MarkSheet
    {
        const int Cells = 4;
        const float Rim = 0.016f;       // of a cell: left off all round, for the cells beside it shine through there

        /// <summary>How many times as wide as what made it a picture of a look is.</summary>
        internal static float WidthOf(MarkLook look) => look switch
        {
            MarkLook.Crumbled => 6f,
            MarkLook.Starred => 14f,
            MarkLook.Splintered => 8f,
            MarkLook.Pierced => 2.7f,
            _ => 7.5f,
        };

        /// <summary>The look that is usual for how a material fails.</summary>
        internal static MarkLook UsualFor(BreakBehaviour behaviour) => behaviour switch
        {
            BreakBehaviour.Masonry => MarkLook.Crumbled,
            BreakBehaviour.Glass => MarkLook.Starred,
            BreakBehaviour.Fibrous => MarkLook.Splintered,
            BreakBehaviour.Ductile => MarkLook.Pierced,
            _ => MarkLook.Chipped,
        };

        /// <summary>One of the pictures of a look.</summary>
        /// <param name="look">The look.</param>
        /// <param name="dice">Which one.</param>
        /// <returns>Its place in the sheet, from 0 to 1.</returns>
        internal static Rect PictureOf(MarkLook look, Dice dice)
        {
            const float side = 1f / Cells, rim = side * Rim;
            int row = look switch { MarkLook.Crumbled => 1, MarkLook.Splintered => 2, MarkLook.Pierced => 3, _ => 0 };
            int column = look == MarkLook.Starred ? Cells - 1 : dice.Below(Cells - 1);
            if (look == MarkLook.Starred) row = dice.Below(Cells);
            return new Rect((column * side) + rim, (row * side) + rim, side - (2f * rim), side - (2f * rim));
        }
    }
}
