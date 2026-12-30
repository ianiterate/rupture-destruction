using System;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The line under the main options that unfolds all others, and says how many there are.</summary>
    public sealed class AdvancedHead : VisualElement
    {
        readonly Glyph fold = new(true) { Open = false };
        readonly Label count;

        /// <summary>Initializes a new instance of the <see cref="AdvancedHead"/> class.</summary>
        /// <param name="turned">It was unfolded, or folded up.</param>
        internal AdvancedHead(Action turned)
        {
            this.Named("advanced");
            var head = this.Put(Lay.Press("", () =>
            {
                Open = !Open;
                turned();
            }, "press advanced__head"));
            head.Put(Lay.Say("Advanced", "heavy advanced__name"));
            count = head.Put(Lay.Say("", "advanced__count"));
            head.Put(fold);
        }

        /// <summary>Whether the others are shown. It stays so from chapter to chapter.</summary>
        internal bool Open
        {
            get => fold.Open;
            set => fold.Open = value;
        }

        /// <summary>Says how many others there are.</summary>
        /// <param name="others">That many.</param>
        /// <param name="moved">How many of them were changed: they are not seen while it is folded.</param>
        internal void Tell(int others, int moved) => count.text = moved == 0 ? $"{others} more" : $"{others} more, {moved} changed";
    }
}
