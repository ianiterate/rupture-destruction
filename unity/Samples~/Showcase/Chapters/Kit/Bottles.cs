using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Bottles of coloured glass, to stand in a row.</summary>
    static class Bottles
    {
        const float Clear = 0.55f;      // how much of what is behind it is hidden

        static readonly string[] colours = { "3f7d4a", "8a5a22", "b9d6d2", "2f5f86", "3f7d4a", "b9d6d2", "8a5a22" };

        /// <summary>How many there are in a row.</summary>
        internal static int InARow => colours.Length;

        /// <summary>One of them.</summary>
        /// <param name="which">Which of the row, from 0.</param>
        /// <param name="pieces">How many pieces it breaks into.</param>
        /// <param name="size">1 for a large one.</param>
        /// <param name="around">How many sides it has.</param>
        internal static BreakableObject One(int which, int pieces, float size = 1f, int around = 48)
        {
            var colour = Style.Hex(colours[which]);
            colour.a = Clear;
            var look = Paints.Glass(colour);
            var outline = System.Array.ConvertAll(Stock.Bottle, one => one * size);
            var made = Stock.Breaks("Bottle", new Shape().Turn(look, outline, around), "Glass", look, one => (one.pieces, one.holdTogether, one.seed, one.openSpeed) = (pieces, false, which + 1, 1.2f));
            Stock.Hull(made, outline);
            Stock.Loosen(made);
            return made;
        }
    }
}
