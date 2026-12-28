using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>How particles of light or smoke come and go.</summary>
    sealed class Cloud
    {
        /// <summary>What they look like: Fire adds light, Smoke covers.</summary>
        internal string Look { get; set; } = "Fire";

        /// <summary>How many there are at once.</summary>
        internal int Count { get; set; } = 40;

        /// <summary>All of them come at once; else they keep coming.</summary>
        internal bool Burst { get; set; } = true;

        /// <summary>How long each lasts, s.</summary>
        internal float Life { get; set; } = 1f;

        /// <summary>How large they are, m: from the smallest to the largest.</summary>
        internal (float Least, float Most) Size { get; set; } = (0.5f, 1.2f);

        /// <summary>How much of that they are at first and in the end.</summary>
        internal (float First, float Last) Grows { get; set; } = (1f, 1f);

        /// <summary>How fast they set out, m/s.</summary>
        internal (float Least, float Most) Speed { get; set; } = (1f, 2f);

        /// <summary>How far they come from the middle, m.</summary>
        internal float Radius { get; set; } = 0.01f;

        /// <summary>How far they spread from the way they go, degrees; over 90 they go every way.</summary>
        internal float Spread { get; set; } = 90f;

        /// <summary>How soon the air stops them.</summary>
        internal float Drag { get; set; }

        /// <summary>How they are drawn on, m/s²: 1 up.</summary>
        internal float Rises { get; set; }

        /// <summary>How they are tossed about, m/s.</summary>
        internal float Tossed { get; set; }

        /// <summary>They stay in the hall as what they come from moves on.</summary>
        internal bool Stays { get; set; }

        /// <summary>Their colours over their life, brighter than white where any is above 1, with how much they cover.</summary>
        internal Color[] Colours { get; set; } = { Color.white };
    }
}
