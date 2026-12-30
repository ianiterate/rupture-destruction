using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Things to cut: with a saw that is moved through them, a laser that is drawn across, and shapes that are carved out.</summary>
    public sealed class CutChapter : Chapter
    {
        const float Floor = 0.35f, Speed = 4.5f, Reach = 9.5f, Radius = 0.95f, High = 1.75f;      // m, m/s
        const float Slope = 38f;    // degrees: steep enough for what is cut to slide off

        Saw saw;
        float along;

        /// <inheritdoc />
        internal override View View => new(new Vector3(1.1f, 2f, 0f), -17f, 6f, 19f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Laser", "Saw", "Carve", "Ball", "Rifle" };

        /// <inheritdoc />
        internal override string Status => saw.Blade.Cuts > 0 ? $"Cuts made by the blade: {saw.Blade.Cuts}" : "";

        /// <inheritdoc />
        private protected override void Build()
        {
            Stock.Plinth(transform, Vector3.zero, new Vector3(15.6f, Floor, 4.4f));
            Breaks("Stone column", () => Stock.Column(), new Vector3(-6f, Floor, 0f), "toughness", "pieces", "insideScale", "closeHoles", "smoothInside");
            Breaks("Concrete wall", () => Stock.Block(new Vector3(3.3f, 3f, 0.4f), "Concrete", "Concrete", "Broken", one => one.pieces = 140), new Vector3(-2.7f, Floor, 0f), "toughness", "pieces", "insideScale", "keepSurface", "separateIslands", "islandSize");
            foreach (float x in new[] { 0.6f, 3.4f }) Trestle(new Vector3(x, Floor, 0f));
            Breaks("Timber", Timber, new Vector3[] { new(2f, Floor + 0.87f, 0f), new(2.1f, Floor + 1.24f, 0f) }, "toughness", "pieces", "insideScale");
            Breaks("Steel beam", () => Stock.Beam(3f, 0.6f), new Vector3(6f, Floor, 0f), "toughness", "pieces");
            saw = Saw.Put(transform, Radius);
            saw.Blade.pushApart = 0.8f;
            Offer("Blade", saw.Blade, "pushApart", "kerfWidth", "strikeEnergy", "cutOnLeaving", "thinnestPart", "cooldown", "wholePieces");
            Does("Run the blade through the row", () =>
            {
                along = -Reach;
                saw.Set(Place);
                saw.Runs = true;
            });
        }

        Pose Place => new(transform.TransformPoint(new Vector3(along, High, 0f)), transform.rotation * Quaternion.Euler(-Slope, 0f, 0f));

        void FixedUpdate()
        {
            if (!saw.Runs) return;
            along += Speed * Time.fixedDeltaTime;
            saw.Go(Place);
            if (along > Reach) saw.Runs = false;
        }

        /// <inheritdoc />
        internal override void Leave() => saw.Runs = false;

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            saw.Runs = false;
        }

        void Trestle(Vector3 at)
        {
            Stock.Solid(transform, at + Vector3.up * 0.8f, new Vector3(0.14f, 0.12f, 1.1f), "Orange");
            foreach (float z in new[] { -0.45f, 0.45f }) Stock.Solid(transform, at + new Vector3(0f, 0.37f, z), new Vector3(0.1f, 0.74f, 0.1f), "Steel");
            Stock.Solid(transform, at + Vector3.up * 0.03f, new Vector3(0.7f, 0.06f, 1.1f), "Steel");
        }

        // Two sawn beams, one on the other.
        static BreakableObject Timber(int which)
        {
            const float thick = 0.36f;
            var made = Stock.Block(new Vector3(4.3f - which * 0.5f, thick, thick), "Timber", "Timber", "Timber", one =>
            {
                (one.pieces, one.ownStyle, one.seed) = (70, true, which + 1);
                (one.style.pattern, one.style.axis) = (FracturePattern.Splinters, FractureAxis.X);
            });
            Stock.Loosen(made);
            return made;
        }
    }
}
