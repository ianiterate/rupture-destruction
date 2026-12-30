using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What every part of a frame carries, drawn over it: take a column away, and its load goes to those beside it.</summary>
    public sealed class LoadsChapter : Chapter
    {
        const float Bite = 0.45f, Foot = 0.75f, Head = 2.7f;       // m

        BakedBuilding frame;
        int taken;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.6f, 4.4f, 0f), -24f, 8f, 26f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Take away", "Ball", "Laser", "Charge", "Rocket" };

        /// <inheritdoc />
        internal override Legend Legend { get; } = new("What a part carries", "what it was made for", "all it can", new(0.25f, 0.9f, 0.4f), new(1f, 0.85f, 0.2f), new(1f, 0.2f, 0.15f));

        /// <inheritdoc />
        internal override string Status => frame.Stress > 0f ? $"The hardest pressed part carries {frame.Stress:P0} of what it can. {frame.StandingShare:P0} stands." : "All of it carries what it was made for.";

        /// <inheritdoc />
        private protected override void Build()
        {
            frame = Raise("Open frame", Vector3.zero);
            var colours = LoadLook.Over(frame, Legend);
            Offer("Frame", frame, "strain", "safety", "bending", "raggedBreak", "giveWayTime", "bendingSafety", "landingCrackReach", "showCracks");
            // (The front row from its middle out, then the middle row.)
            Does("Take a column away", () => { if (taken < 8) Take(Column(taken++)); });
            Does("Take the whole front row", () =>
            {
                for (int i = 0; i < 4; i++) Take(Column(i));
                taken = 4;
            });
            Does("Colours on and off", () => colours.enabled = !colours.enabled);
        }

        static Vector3 Column(int which)
        {
            var corner = Frames.Corner;
            int across = (which % 4) switch { 0 => 1, 1 => 2, 2 => 0, _ => 3 };
            return new Vector3(across * Frames.Apart - corner.x, 0f, which / 4 * Frames.Apart - corner.z);
        }

        // From its foot to its head, a few bites above one another.
        void Take(Vector3 at)
        {
            for (float y = Foot; y < Head; y += Bite) frame.Remove(transform.TransformPoint(at + Vector3.up * y), Bite);
        }

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            taken = 0;
        }
    }
}
