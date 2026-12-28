using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Rupture.Showcase
{
    /// <summary>Lays the picture of the screen over that of the hall, for a film, as the graphics card does when both are drawn at once.</summary>
    static class Mixed
    {
        const int Fine = 4096;

        static readonly float[] light = System.Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, 256)), i => Mathf.GammaToLinearSpace(i / 255f));
        static readonly byte[] shown = System.Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, Fine + 1)), i => (byte)Mathf.RoundToInt(255f * Mathf.LinearToGammaSpace(i / (float)Fine)));

        /// <summary>Keeps them as one picture.</summary>
        /// <param name="file">Where.</param>
        /// <param name="below">The hall.</param>
        /// <param name="over">The screen, with how much of the hall each point of it hides.</param>
        /// <param name="wide">Points across.</param>
        /// <param name="high">Points down.</param>
        internal static void Keep(string file, Color32[] below, Color32[] over, int wide, int high)
        {
            for (int i = 0; i < below.Length; i++)
            {
                var (under, on) = (below[i], over[i]);
                if (on.a == 0) continue;
                float left = 1f - on.a / 255f;
                below[i] = new Color32(Mix(under.r, on.r, left), Mix(under.g, on.g, left), Mix(under.b, on.b, left), 255);
            }

            File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(below, GraphicsFormat.R8G8B8A8_SRGB, (uint)wide, (uint)high, 0, 92));
        }

        static byte Mix(byte under, byte on, float left) => shown[(int)(Mathf.Clamp01(light[on] + light[under] * left) * Fine)];
    }
}
