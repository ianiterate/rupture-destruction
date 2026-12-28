using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A small building, blown up and seen again: forwards, slowly, backwards, or at any moment that is drawn to.</summary>
    public sealed class ReplayChapter : Chapter
    {
        /// <inheritdoc />
        internal override View View => new(new Vector3(0.9f, 4f, 0f), -26f, 5f, 26f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Rocket", "Ball", "Charge" };

        /// <inheritdoc />
        internal override bool ShowsReplay => true;

        /// <inheritdoc />
        internal override string Status => $"{Common.Replay.Bodies} bodies and pieces in the recording";

        /// <inheritdoc />
        private protected override void Build()
        {
            var building = Raise("Small building", new Vector3(-2f, 0f, 0f));
            Breaks("Columns", _ => Stock.Column(), new Vector3[] { new(5f, 0f, -1.8f), new(7.4f, 0f, 0.6f) }, "pieces", "toughness");
            Offer("Recorder", Common.Replay, "rate", "longest", "keepLast", "recordDust", "restoreAfterRewind", "ignoreTimeScale");
            Offer("Building", building, "largeToSmall", "safety", "raggedBreak", "landingCrackReach", "pieceLife");
            var charge = Made.Of<RuptureBomb>(transform, "Charge", new Vector3(-2.4f, 1.1f, -0.6f), one => (one.energy, one.options.radius) = (1.4e7f, 5f));
            var look = Made.Of<Explosion>(transform, "Explosion");
            Offer("Charge inside", charge, "energy", "options.radius", "options.falloff", "delay");
            charge.Exploded += (_, _) =>
            {
                look.At(charge.transform.position, charge.Radius);
                Common.Eye.Shake(1f);
            };
            Does("Blow it up", charge.Explode);
        }
    }
}
