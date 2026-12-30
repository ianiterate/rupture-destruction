using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// What a field does to all that is in it. An earthquake under a low building and a high one, each of which sways at its own rate; a shockwave
    /// to set off anywhere; and one that holds still in mid-air whatever comes loose.
    /// </summary>
    public sealed class FieldsChapter : Chapter
    {
        static readonly (string says, float shake, float rate)[] quakes = { ("Slow quake", 0.3f, 1.9f), ("Quick quake", 0.42f, 5f), ("Strong quake", 0.7f, 3f) };

        RuptureField quake, hold;
        Seismograph graph;
        Hum rumble;
        BakedBuilding low, high;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.9f, 7.9f, 0f), -21f, 4f, 36f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Shockwave", "Twister", "Charge", "Ball", "Rocket" };

        /// <inheritdoc />
        internal override string Status => $"The low building: {low.StandingShare:P0} stands. The high one: {high.StandingShare:P0}." + (graph.Felt > 0.01f ? $" The ground shakes at {graph.Felt:P0} of gravity." : "") + (hold.Acting ? " What is loose is held." : "");

        /// <inheritdoc />
        private protected override void Build()
        {
            quake = Zone("Earthquake", one => (one.shake, one.shakeRate, one.lasts) = (quakes[0].shake, quakes[0].rate, 9f));
            hold = Zone("Hold", one => one.hold = true);
            Offer("Earthquake", quake, "shake", "shakeRate", "lasts", "weaken", "waveSpeed", "waveLength", "load", "damage");
            Offer("Hold", hold, "hold", "lasts", "lift", "spin", "outward", "forward", "heaviest", "wakesRubble", "temperature");
            low = Raise("Low building", new Vector3(-4.7f, 0f, 2.6f));
            high = Raise("High building", new Vector3(4.4f, 0f, 2.6f));
            foreach (var one in new[] { low, high }) Offer(one.name, one, "largeToSmall", "strain", "safety", "raggedBreak", "bending", "landingCrackReach");
            Breaks("Crates", i => Stock.Crate(0.9f, i + 1), new Vector3[] { new(1.2f, 0f, -5.2f), new(2.3f, 0f, -5.5f), new(1.7f, 0.9f, -5.3f) }, "pieces", "toughness", "holdTogether");
            for (int i = 0; i < 4; i++) Cone.Put(transform, new Vector3(-3.6f + i * 1.15f, 0f, -6.1f - i % 2 * 0.35f));
            graph = Made.Of<Seismograph>(transform, "Seismograph", new Vector3(-6.9f, 0f, -7.6f));
            graph.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
            rumble = Hum.Put(transform, "fire", 1f, 0.5f);
            rumble.Pitch = 0.32f;
            foreach (var one in quakes) Does(one.says, () => Quake(one.shake, one.rate));
            Does("Hold what is loose, let go", () =>
            {
                if (hold.Acting) hold.Stop();
                else hold.Fire();
            });
        }

        // It reaches as far as the bay does, and no farther.
        RuptureField Zone(string name, System.Action<RuptureField> set) => Made.Of<RuptureField>(transform, name, Vector3.up * 11f, one =>
        {
            (one.fromStart, one.outward, one.shape, one.size, one.falloff) = (false, 0f, FieldShape.Box, new Vector3(20f, 26f, 21f), BlastFalloff.None);
            set(one);
        });

        void Quake(float shake, float rate)
        {
            Set(quake, ("shake", shake), ("shakeRate", rate));
            quake.Fire();
        }

        void Update() => rumble.Strength = Mathf.Clamp01(graph.Felt * 2f);

        /// <inheritdoc />
        internal override void Leave() => Still();

        void Still()
        {
            quake.Stop();
            hold.Stop();
            graph.Clear();
        }

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            Still();
        }
    }
}
