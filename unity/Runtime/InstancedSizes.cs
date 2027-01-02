using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How many things go in one instanced call. Under OpenGL ES, and so in a browser, Unity cuts a call in draws of 127 things and makes another shader program for each size of draw: up
    /// to 2, 32, 64, 96 and 127 things (one for all on Apple's graphics cards). It makes each at the first draw of that size, which held up a game on Windows for many frames just
    /// when the first house broke. So what is left over after the full draws goes in one or two of at most 64 here, and every material is drawn once in each size while the game starts.
    /// </summary>
    static class InstancedSizes
    {
        /// <summary>The most things in one call: Unity takes no more.</summary>
        internal const int Most = 1023;

        const int Full = 127, Rest = 64;
        const int Frames = 4;           // (one may not be drawn at all: behind a loading screen, say)
        static readonly int[] sizes = { 2, 32, Rest, Full };
        static readonly Matrix4x4[] specks = new Matrix4x4[Full];
        static readonly Dictionary<(Material material, bool shadow), (int times, int frame)> warmed = new();

        /// <summary>How many of them go in the next call.</summary>
        /// <param name="left">How many are still to be drawn.</param>
        /// <returns>One at least, if any are left.</returns>
        internal static int Next(int left)
        {
            if (!OpenGles.SizesApart) return Mathf.Min(left, Most);
            return left < Full ? Mathf.Min(left, Rest) : Mathf.Min(left, Most) / Full * Full;
        }

        /// <summary>Draws a material in every size, too small to see: in the first few frames that ask for it, and once in each.</summary>
        /// <param name="how">The material, and how it casts a shadow.</param>
        /// <param name="mesh">What to draw.</param>
        /// <param name="sub">Which part of it.</param>
        /// <param name="speck">Where, and how small.</param>
        /// <returns>How many calls that took.</returns>
        internal static int Warm(RenderParams how, Mesh mesh, int sub, Matrix4x4 speck)
        {
            if (!OpenGles.SizesApart || !mesh || !how.material) return 0;
            var key = (how.material, how.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
            warmed.TryGetValue(key, out var so);
            if (so.times == Frames || (so.times > 0 && so.frame == Time.frameCount)) return 0;
            warmed[key] = (so.times + 1, Time.frameCount);
            System.Array.Fill(specks, speck);
            foreach (int size in sizes) Graphics.RenderMeshInstanced(how, mesh, sub, specks, size);
            return sizes.Length;
        }

        /// <summary>Forgets which materials were drawn: with the last building, as what Unity unloads after it has to be made again.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Forget() => warmed.Clear();
    }
}
