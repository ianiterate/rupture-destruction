// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How the surface of a material cracks. Null where it does not: steel bends.</summary>
    sealed class CrackStyle
    {
        /// <summary>How far a crack runs that is as wide as it gets where it begins, m.</summary>
        internal float reach;

        /// <summary>How wide it gets, m. (Wider than in life: it has to be seen from across the street.)</summary>
        internal float widest;

        /// <summary>How far it strays from the line between two pieces, as a share of that line.</summary>
        internal float strays;

        /// <summary>Whether it goes up and along in steps, as mortar does.</summary>
        internal bool steps;

        /// <summary>How much harder one line can be to crack than the next, as a share: with more, a crack takes more turns.</summary>
        internal float uneven;

        /// <summary>How many times harder it is to crack across the grain.</summary>
        internal float across = 1f;

        /// <summary>By how much the lines that would close a ring lag behind: with more, cracks branch and do not form a net.</summary>
        internal float ring;

        /// <summary>How wide the cracks are round a piece that was struck out, 0 to 1.</summary>
        internal float besideHole;

        /// <summary>How wide the cracks are round a bullet mark, 0 to 1. (A second one there adds to it.)</summary>
        internal float byBullet;

        /// <summary>Whether it is seen through, and its cracks shine.</summary>
        internal bool clear;

        static readonly CrackStyle Concrete = new() { reach = 1.8f, widest = 0.012f, strays = 0.11f, uneven = 1.2f, ring = 0.4f, besideHole = 0.55f, byBullet = 0.12f };
        static readonly CrackStyle Brick = new() { reach = 2.2f, widest = 0.011f, steps = true, uneven = 1.6f, ring = 0.4f, besideHole = 0.6f, byBullet = 0.12f };
        static readonly CrackStyle Timber = new() { reach = 2.6f, widest = 0.008f, strays = 0.02f, uneven = 0.8f, across = 9f, ring = 0.5f, besideHole = 0.7f, byBullet = 0.2f };
        static readonly CrackStyle Glass = new() { reach = 7f, widest = 0.003f, uneven = 0.5f, ring = 0.15f, besideHole = 1f, byBullet = 0.6f, clear = true };

        /// <summary>How wide the cracks are round the mark of a bullet, 0 to 1.</summary>
        /// <param name="calibre">How thick the bullet is, m.</param>
        internal float Shot(float calibre) => byBullet * Mathf.Sqrt(calibre / BulletFlight.Usual);

        /// <summary>The style of a material.</summary>
        /// <param name="behaviour">How it fails.</param>
        /// <returns>Null: it does not crack.</returns>
        internal static CrackStyle Of(BreakBehaviour behaviour) => behaviour switch
        {
            BreakBehaviour.Brittle => Concrete,
            BreakBehaviour.Masonry => Brick,
            BreakBehaviour.Fibrous => Timber,
            BreakBehaviour.Glass => Glass,
            _ => null,
        };
    }
}
