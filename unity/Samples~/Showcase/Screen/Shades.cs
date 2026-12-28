using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Pictures that go from one colour to the next: the dark behind what is written over the hall, and the scale of colours.</summary>
    static class Shades
    {
        const int Wide = 256;

        /// <summary>Dark on the left, and clear on the right.</summary>
        /// <param name="stops">How dark it is, 0 to 1, at each share of its width.</param>
        internal static Texture2D Dark(params (float at, float dark)[] stops)
        {
            return Made(share =>
            {
                int next = 1;
                while (next < stops.Length - 1 && share > stops[next].at) next++;
                var (from, to) = (stops[next - 1], stops[next]);
                float dark = Mathf.Lerp(from.dark, to.dark, Mathf.InverseLerp(from.at, to.at, share));
                // (The screen is mixed as light is, where half of a dark one hides less than the eye expects.)
                return new Color(Style.Night.r, Style.Night.g, Style.Night.b, 1f - (1f - dark) * (1f - dark));
            });
        }

        /// <summary>The colours of a scale, one after the other.</summary>
        internal static Texture2D Scale(IReadOnlyList<Color> colours)
        {
            return Made(share =>
            {
                float along = share * (colours.Count - 1);
                int from = Mathf.Min((int)along, colours.Count - 2);
                return Color.Lerp(colours[from], colours[from + 1], along - from);
            });
        }

        static Texture2D Made(System.Func<float, Color> at)
        {
            var made = new Texture2D(Wide, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < Wide; i++) made.SetPixel(i, 0, at(i / (Wide - 1f)));
            made.Apply(false, true);
            return made;
        }
    }
}
