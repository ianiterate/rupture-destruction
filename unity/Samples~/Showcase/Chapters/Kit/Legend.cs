using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What colours mean, from one end of a scale to the other.</summary>
    sealed class Legend
    {
        /// <summary>Initializes a new instance of the <see cref="Legend"/> class.</summary>
        /// <param name="title">What they show.</param>
        /// <param name="least">What the first colour means.</param>
        /// <param name="most">What the last one means.</param>
        /// <param name="colours">They, evenly spread.</param>
        internal Legend(string title, string least, string most, params Color[] colours) => (Title, Least, Most, Colours) = (title, least, most, colours);

        /// <summary>What they show.</summary>
        internal string Title { get; }

        /// <summary>What the first colour means.</summary>
        internal string Least { get; }

        /// <summary>What the last one means.</summary>
        internal string Most { get; }

        /// <summary>They, evenly spread.</summary>
        internal IReadOnlyList<Color> Colours { get; }

        /// <summary>The colour of a share of the scale.</summary>
        /// <param name="share">0 to 1.</param>
        internal Color At(float share)
        {
            float along = Mathf.Clamp01(share) * (Colours.Count - 1);
            int from = Mathf.Min((int)along, Colours.Count - 2);
            return Color.Lerp(Colours[from], Colours[from + 1], along - from);
        }
    }
}
