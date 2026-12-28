using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A bar of colours with what they mean at either end.</summary>
    public sealed class LegendBar : VisualElement
    {
        readonly Label title, least, most;
        readonly VisualElement bar;
        Texture2D made;

        /// <summary>Initializes a new instance of the <see cref="LegendBar"/> class.</summary>
        internal LegendBar()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("legend");
            title = this.Put(Lay.Say("", "heavy legend__title"));
            bar = this.Put(Lay.Box("legend__bar"));
            var ends = this.Put(Lay.Box("legend__ends"));
            (least, most) = (ends.Put(Lay.Say("", "legend__end")), ends.Put(Lay.Say("", "legend__end")));
            this.Show(false);
        }

        /// <summary>Shows it, or nothing.</summary>
        /// <param name="legend">What the colours mean; null hides it.</param>
        internal void Tell(Legend legend)
        {
            this.Show(legend != null);
            if (made) Object.Destroy(made);
            if (legend == null) return;
            (title.text, least.text, most.text) = (legend.Title, legend.Least, legend.Most);
            bar.style.backgroundImage = made = Shades.Scale(legend.Colours);
        }
    }
}
