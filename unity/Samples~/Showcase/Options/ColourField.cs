using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A colour: a patch of it, and when that is pressed its hue, how full it is and how bright.</summary>
    public sealed class ColourField : VisualElement
    {
        readonly VisualElement patch, below;
        readonly Track hue = new(0.0, 1.0, 0.005), full = new(0.0, 1.0, 0.005), bright = new(0.0, 1.0, 0.005);
        Color now;

        /// <summary>Initializes a new instance of the <see cref="ColourField"/> class.</summary>
        /// <param name="below">What its sliders are put under.</param>
        internal ColourField(VisualElement below)
        {
            this.Named("colour clicks");
            patch = this.Put(Lay.Box("colour__patch"));
            this.below = below.Put(Lay.Box("colour__tracks"));
            foreach (var (name, one) in new[] { ("Hue", hue), ("Fullness", full), ("Brightness", bright) })
            {
                var row = this.below.Put(Lay.Box("colour__row"));
                row.Put(Lay.Say(name, "colour__name"));
                row.Put(one);
                one.Moved += _ => Mix();
            }

            this.below.Show(false);
            RegisterCallback<ClickEvent>(_ => this.below.Show(!this.below.Shows()));
        }

        /// <summary>Another was mixed.</summary>
        internal event Action<Color> Mixed;

        /// <summary>Shows one.</summary>
        internal void Tell(Color colour)
        {
            now = colour;
            patch.style.backgroundColor = new Color(colour.r, colour.g, colour.b);
            if (hue.Held || full.Held || bright.Held) return;
            Color.RGBToHSV(colour, out float h, out float s, out float v);
            hue.Stand(h);
            full.Stand(s);
            bright.Stand(v);
        }

        void Mix()
        {
            var mixed = Color.HSVToRGB((float)hue.Value, (float)full.Value, (float)bright.Value);
            mixed.a = now.a;
            Mixed?.Invoke(mixed);
        }
    }
}
