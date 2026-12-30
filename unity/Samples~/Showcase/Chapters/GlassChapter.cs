using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Glass: a shop front of six panes, a laminated pane that stays in its frame, and bottles on a bench.</summary>
    public sealed class GlassChapter : Chapter
    {
        const float Wide = 2.5f, High = 2.3f, Post = 0.12f, Foot = 0.35f, Left = -7.6f, Thick = 0.012f;

        static readonly string[] web = { "style.rings", "style.rays", "toughness", "holdTogether", "style.webRadius", "style.randomRings", "style.ringFocus", "style.randomRays", "style.pattern", "pieces" };
        Recut front;

        /// <inheritdoc />
        internal override View View => new(new Vector3(1f, 2.5f, 0f), -17f, 3.5f, 19.5f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Rifle", "Ball", "Touch", "Charge", "Rocket" };

        /// <inheritdoc />
        internal override string Status => $"{front.All.Count(one => !one.IsBroken)} of {front.All.Count()} panes of the shop front whole";

        /// <inheritdoc />
        private protected override void Build()
        {
            Stock.Plinth(transform, new Vector3(-3.6f, 0f, 0.6f), new Vector3(9.2f, Foot, 4.4f));
            var places = new List<Vector3>();
            for (int row = 0; row < 2; row++) for (int i = 0; i < 3; i++) places.Add(new Vector3(Left + (i + 0.5f) * (Wide + Post) + Post / 2f, Foot + Post + row * (High + Post), 0f));
            Frame(new Vector3(Left, Foot, 0f), 3, 2);
            front = Breaks("Shop front", i => Pane(new Vector3(Wide, High, Thick), i + 1, one => one.holdTogether = false), places, web);
            Stock.Plinth(transform, new Vector3(3f, 0f, 0f), new Vector3(3.4f, Foot, 1.6f), "Laminated");
            Frame(new Vector3(3f - Wide / 2f - Post, Foot, 0f), 1, 1);
            Breaks("Laminated pane", () => Pane(new Vector3(Wide, High, Thick * 2f), 9, one => (one.holdTogether, one.toughness) = (true, 3f)), new Vector3(3f, Foot + Post, 0f), web);
            Bench(new Vector3(6.6f, 0f, -1.2f));
            Does("Break the shop front", () => { foreach (var one in front.All) one.Break(one.transform.TransformPoint(new Vector3(0.3f, 1.3f, 0f)), transform.forward * 4f); });
        }

        static BreakableObject Pane(Vector3 size, int seed, Action<BreakableObject> more) => Stock.Block(size, "Glass", "Glass", "Glass", one =>
        {
            (one.ownStyle, one.seed) = (true, seed);
            (one.style.pattern, one.style.axisMode, one.style.rings, one.style.rays) = (FracturePattern.Radial, AxisMode.Thinnest, 7, 18);
            more(one);
        });

        // Posts and rails of black steel, from its lower left corner.
        void Frame(Vector3 from, int across, int rows)
        {
            float wide = across * (Wide + Post) + Post, high = rows * (High + Post) + Post;
            for (int i = 0; i <= across; i++) Stock.Solid(transform, from + new Vector3(Post / 2f + i * (Wide + Post), high / 2f, 0f), new Vector3(Post, high, 0.16f), "Steel");
            for (int row = 0; row <= rows; row++) for (int i = 0; i < across; i++) Stock.Solid(transform, from + new Vector3(Post + Wide / 2f + i * (Wide + Post), Post / 2f + row * (High + Post), 0f), new Vector3(Wide, Post, 0.16f), "Steel");
            // (Struts to the back hold it up.)
            foreach (int i in new[] { 0, across })
                Stock.Shown(transform, new Pose(from + new Vector3(Mathf.Clamp(i * (Wide + Post), 0.06f, wide - 0.06f), high * 0.43f, high * 0.2f), Quaternion.Euler(-24f, 0f, 0f)), new Vector3(0.08f, high * 0.95f, 0.08f), "Steel");
        }

        // A bench of planks with seven bottles on it.
        void Bench(Vector3 at)
        {
            Stock.Solid(transform, at + new Vector3(0f, 0.96f, 0f), new Vector3(3f, 0.08f, 0.7f), "Timber");
            foreach (float x in new[] { -1.2f, 1.2f }) Stock.Solid(transform, at + new Vector3(x, 0.46f, 0f), new Vector3(0.12f, 0.92f, 0.6f), "Timber");
            Breaks("Bottles", i => Bottles.One(i, 45), Enumerable.Range(0, Bottles.InARow).Select(i => at + new Vector3(-1.2f + i * 0.4f, 1f, 0.08f - i % 2 * 0.16f)).ToArray(), "openSpeed", "toughness", "holdTogether", "pieceLife", "pieceEnd", "pieces", "style.pattern");
        }
    }
}
