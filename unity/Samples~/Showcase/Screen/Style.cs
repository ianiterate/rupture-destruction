using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The three colours of Rupture, for what is drawn by code. What is laid out has them from Screen.uss.</summary>
    static class Style
    {
        internal static readonly Color Ink = new Color32(0x17, 0x18, 0x1b, 0xff), Cream = new Color32(0xf1, 0xec, 0xe2, 0xff), Orange = new Color32(0xf0, 0x4a, 0x1a, 0xff);

        /// <summary>What panels are filled with.</summary>
        internal static readonly Color Pane = new(0.075f, 0.079f, 0.09f);

        /// <summary>What lies over the hall behind what is written on it.</summary>
        internal static readonly Color Night = new(0.05f, 0.052f, 0.06f);

        /// <summary>Cream that lets this much of what is under it through.</summary>
        /// <param name="share">0 nothing of it, 1 solid.</param>
        internal static Color Faint(float share) => new(Cream.r, Cream.g, Cream.b, share);

        /// <summary>The same on a panel, mixed beforehand: the screen itself would mix it as light, and far too bright.</summary>
        /// <param name="share">0 the panel, 1 cream.</param>
        internal static Color On(float share) => Color.Lerp(Pane, Cream, share);

        /// <summary>A colour from its hex digits, such as "f04a1a".</summary>
        internal static Color Hex(string digits) => ColorUtility.TryParseHtmlString("#" + digits, out var made) ? made : throw new System.FormatException($"\"{digits}\" is no colour");
    }
}
