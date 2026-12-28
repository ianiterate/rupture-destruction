using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Writes vertex colours into a mesh in four bytes a corner: a quarter of what four floats take, for the same picture. Colours
    /// brighter than 1 do not go into bytes, and stay as they are.
    /// </summary>
    static class VertexColours
    {
        // (A little over 1 is a rounding of the cut.)
        const float Brightest = 1.01f;

        /// <summary>Gives a mesh its colours.</summary>
        /// <param name="mesh">The mesh. Its corners are in it already.</param>
        /// <param name="colours">A colour for each of them.</param>
        internal static void Set(Mesh mesh, IReadOnlyList<Color> colours)
        {
            var bytes = new Color32[colours.Count];
            for (int i = 0; i < bytes.Length; i++)
            {
                var c = colours[i];
                if (TooBright(c))
                {
                    mesh.SetColors(new List<Color>(colours));
                    return;
                }

                bytes[i] = InBytes(c);
            }

            mesh.SetColors(bytes);
        }

        /// <summary>Whether a colour is brighter than four bytes can say.</summary>
        /// <param name="colour">The colour.</param>
        /// <returns>True: they would dim it.</returns>
        internal static bool TooBright(Color colour) => colour.r > Brightest || colour.g > Brightest || colour.b > Brightest || colour.a > Brightest;

        /// <summary>A colour in four bytes, each the nearest there is.</summary>
        /// <param name="colour">The colour.</param>
        /// <returns>The same in bytes.</returns>
        internal static Color32 InBytes(Color colour) => new(InByte(colour.r), InByte(colour.g), InByte(colour.b), InByte(colour.a));

        static byte InByte(float part) => (byte)((Mathf.Clamp01(part) * 255f) + 0.5f);
    }
}
