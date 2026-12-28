using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace Rupture.Showcase
{
    /// <summary>Words painted on the hall and on what stands in it.</summary>
    static class Words
    {
        const int Sampled = 96, Capital = 67;       // points, and how tall a capital of that size is

        static FontAsset letters;
        static readonly Dictionary<Color, Material> paints = new();

        /// <summary>Forgets what an earlier run made.</summary>
        internal static void Begin()
        {
            letters = FontAsset.CreateFontAsset(Stores.Get<Font>("BarlowCondensed-ExtraBold"), Sampled, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            paints.Clear();
        }

        /// <summary>Paints words on something.</summary>
        /// <param name="under">What they belong to.</param>
        /// <param name="text">They.</param>
        /// <param name="at">Where, as seen from it; they are read along +Z.</param>
        /// <param name="high">How tall capitals are, m.</param>
        /// <param name="colour">The paint.</param>
        /// <param name="fromLeft">Whether they begin there; else that is their middle.</param>
        internal static void Say(Transform under, string text, Pose at, float high, Color colour, bool fromLeft = false)
        {
            letters.TryAddCharacters(text);
            float scale = high / Capital, wide = 0f;
            foreach (char one in text) wide += Glyph(one).metrics.horizontalAdvance;
            var made = new MeshMaker();
            float pen = fromLeft ? 0f : -wide / 2f;
            foreach (char one in text) pen += Letter(made, Glyph(one), pen, scale);
            var drawn = made.Finish(text, Paint(colour), under, false);
            drawn.transform.SetLocalPositionAndRotation(at.position, at.rotation);
        }

#pragma warning disable CS0618 // Where a letter lies in the picture of all of them is told in no other way yet.
        static UnityEngine.TextCore.Glyph Glyph(char letter) => letters.TryGetGlyphIndex(letter, out uint index) && letters.glyphTable.Find(one => one.index == index) is { } glyph ? glyph : throw new KeyNotFoundException($"The hall's letters have no {letter}");
#pragma warning restore CS0618

        static float Letter(MeshMaker made, UnityEngine.TextCore.Glyph glyph, float pen, float scale)
        {
            var (size, rect) = (glyph.metrics, glyph.glyphRect);
            float edge = letters.atlasPadding, side = letters.atlasWidth;
            float left = pen + size.horizontalBearingX - edge, top = size.horizontalBearingY - Capital / 2f + edge, right = left + size.width + 2f * edge, low = top - size.height - 2f * edge;
            if (rect.width == 0) return size.horizontalAdvance;
            Vector2 from = new Vector2(rect.x - edge, rect.y - edge) / side, to = new Vector2(rect.x + rect.width + edge, rect.y + rect.height + edge) / side;
            int first = made.Put(new Vector3(left, low) * scale, Vector3.back, from);
            made.Put(new Vector3(left, top) * scale, Vector3.back, new Vector2(from.x, to.y));
            made.Put(new Vector3(right, top) * scale, Vector3.back, to);
            made.Put(new Vector3(right, low) * scale, Vector3.back, new Vector2(to.x, from.y));
            made.Quad(first, first + 1, first + 2, first + 3);
            return size.horizontalAdvance;
        }

        static Material Paint(Color colour)
        {
            if (paints.TryGetValue(colour, out var paint)) return paint;
            paints[colour] = paint = new Material(Stores.Look("Words")) { name = "Words", color = colour };
            paint.SetTexture("_Letters", letters.atlasTexture);
            return paint;
        }
    }
}
