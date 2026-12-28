using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A bomb among columns, one of them behind a wall that shields it, and a fan that takes along what is loose.</summary>
    public sealed class BlastChapter : Chapter
    {
        const float Far = 3.7f;     // m from the bomb
        const int Shield = 28;      // the layer of what stops the blast: any that nothing else is on

        RuptureBomb bomb;
        GameObject drums;
        Fan fan;
        float freed;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.6f, 2.4f, 0f), -14f, 9f, 21f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Charge", "Rocket", "Wind", "Twister", "Ball" };

        /// <inheritdoc />
        internal override string Status => (freed > 0f ? $"The blast broke {freed / 1000f:0.0} t free. " : "") + (fan.Runs ? $"The fan pushes {fan.Wind.Pushing} pieces" : "");

        /// <inheritdoc />
        private protected override void Build()
        {
            Bomb();
            Offer("Bomb", bomb, "energy", "options.radius", "options.falloff", "options.chaos", "delay");
            // (One stands behind a wall of the hall's own blocks, as far away as the others.)
            Stock.Solid(transform, new Vector3(-2f, 1.35f, 0f), new Vector3(0.6f, 2.7f, 2.4f), "Block").layer = Shield;
            Stock.Shown(transform, new Pose(new Vector3(-2f, 2.5f, 0f), Quaternion.identity), new Vector3(0.62f, 0.14f, 2.42f), "Orange");
            Breaks("Columns", _ => Stock.Column(), new Vector3[] { new(-Far, 0f, 0f), new(Far, 0f, 0f), new(0f, 0f, Far) }, "toughness", "pieces", "pieceLife");
            Breaks("Crates", i => Stock.Crate(0.9f, i + 1), new Vector3[] { new(1.9f, 0f, -3.3f), new(3f, 0f, -3.1f), new(4.3f, 0f, -2.6f), new(2.4f, 0.9f, -3.2f) }, "pieces", "toughness", "holdTogether");
            Breaks("Brick wall", () => Bricks(new Vector3(4.6f, 2.7f, 0.25f)), new Vector3(4.4f, 0f, 4.6f), "toughness", "pieces", "holdTogether");
            // (Two rows of cones before the fan: light enough to go with it.)
            for (int row = 0; row < 4; row++) for (int i = 0; i < 2; i++) Cone.Put(transform, new Vector3(-5.4f + row * 0.95f, 0f, 3.2f - row * 0.4f - i * 0.95f));
            fan = Made.Of<Fan>(transform, "Fan", new Vector3(-7.4f, 0f, 3.4f));
            fan.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, 0f, -0.42f));
            fan.Wind.transform.localPosition = new Vector3(0f, 2.2f, 8.6f);
            (fan.Wind.size, fan.Wind.strength) = (new Vector3(8f, 4.4f, 16f), 15f);
            Offer("Wind", fan.Wind, "strength", "gusts", "gustSize", "gustSpeed", "heaviest", "movesDust", "size");
            Does("Set off the bomb", bomb.Explode);
            Does("Fan on and off", () => fan.Runs = !fan.Runs);
        }

        static BreakableObject Bricks(Vector3 size) => Stock.Block(size, "Brick", "Brick", "BrickInside", one =>
        {
            (one.pieces, one.ownStyle) = (240, true);
            one.style.pattern = FracturePattern.Bricks;
        });

        // Three drums strapped together, with a charge on top.
        void Bomb()
        {
            var shape = new Shape();
            for (int i = 0; i < 3; i++) shape.Turn(Paints.Steel(Style.Orange, 0.45f), Stock.Drum, 40, new Pose(Quaternion.Euler(0f, i * 120f, 0f) * Vector3.right * 0.36f, Quaternion.identity));
            drums = shape.Under(transform, "Drums").gameObject;
            Made.Of<ChargeLook>(drums.transform, "Charge", Vector3.up * 0.88f).transform.localScale = Vector3.one * 1.3f;
            var look = Made.Of<Explosion>(transform, "Explosion");
            bomb = Made.Of<RuptureBomb>(transform, "Bomb", Vector3.up * 0.9f, one => (one.energy, one.options.radius, one.options.shieldedBy) = (3e6f, 6.5f, 1 << Shield));
            bomb.Exploded += (_, mass) =>
            {
                freed = mass;
                drums.SetActive(false);
                look.At(bomb.transform.position, bomb.Radius);
                Common.Eye.Shake(1f);
            };
        }

        /// <inheritdoc />
        internal override void Leave() => fan.Runs = false;

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            (freed, fan.Runs) = (0f, false);
            drums.SetActive(true);
        }
    }
}
