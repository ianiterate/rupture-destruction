using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Twelve slabs alike, each cut in another pattern, and a larger one to make a pattern of one's own on.</summary>
    public sealed class PatternsChapter : Chapter
    {
        const float Apart = 1.95f, Left = -8f, Ledge = 2.7f, Push = 3.5f;

        static readonly FracturePattern[] slabs =
        {
            FracturePattern.Voronoi, FracturePattern.Splinters, FracturePattern.Slabs, FracturePattern.Radial, FracturePattern.Bricks, FracturePattern.Hexagon,
            FracturePattern.Voxels, FracturePattern.Tets, FracturePattern.Thickness, FracturePattern.Slice, FracturePattern.Slices, FracturePattern.Custom,
        };

        // Where the mortar is in the picture the brick slab has: it comes apart along the joints one sees.
        readonly BrickJoints joints = new();

        Recut own;
        Material face;

        /// <inheritdoc />
        internal override View View => new(new Vector3(1f, 2.4f, 0f), -12f, 5f, 21f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Ball", "Rifle", "Rocket", "Touch", "Charge", "Carve" };

        /// <inheritdoc />
        internal override string Status
        {
            get
            {
                var one = own.All.First();
                if (!one.IsReady) return "Your own: it is being cut";
                return "Your own: " + (one.IsBroken ? "broken" : $"cut in the {one.style.pattern} pattern");
            }
        }

        /// <inheritdoc />
        private protected override void Build()
        {
            // (The broken faces are painted: the pattern is what is to be seen here.)
            face = new Material(Stores.Look("StoneInside")) { color = Color.Lerp(Style.Orange, Style.Hex("d9b59a"), 0.25f) };
            Stock.Plinth(transform, new Vector3(Left + Apart * 2.5f, 0f, 2.6f), new Vector3(Apart * 6f + 0.2f, Ledge, 1.5f));
            Stock.Plinth(transform, new Vector3(Left + Apart * 2.5f, 0f, -0.6f), new Vector3(Apart * 6f + 0.2f, 0.4f, 1.6f));
            for (int i = 0; i < slabs.Length; i++) Stock.Name(transform, slabs[i].ToString(), Place(i) + new Vector3(0f, -0.21f, i < 6 ? -0.81f : -0.76f), 0.17f, Style.Ink);
            own = Breaks("Your own", () => Slab(new Vector3(3f, 3.7f, 0.6f), FracturePattern.Voronoi, 60, 3), new Vector3(6.3f, 0.4f, 0f), "style.pattern", "pieces", "seed", "crackWidth", "style.axisMode", "style.axis", "style.strength", "style.rings", "style.rays", "style.cellSize", "style.jitter", "focusStrength", "clusters");
            Stock.Plinth(transform, new Vector3(6.3f, 0f, 0f), new Vector3(3.6f, 0.4f, 1.8f), "Your own");
            var twelve = Breaks("All twelve", i => Slab(new Vector3(1.5f, 1.75f, 0.42f), slabs[i], 40, i + 3), Enumerable.Range(0, slabs.Length).Select(Place).ToArray(), "pieces", "holdTogether", "crackWidth", "clusters", "focusStrength", "unevenness", "material");
            Offer("Joints of the bricks", twelve, _ => joints, nameof(BrickJoints.fromPicture), nameof(BrickJoints.tileSize), nameof(BrickJoints.rows), nameof(BrickJoints.bricksInARow), nameof(BrickJoints.rowOffset), nameof(BrickJoints.variation));
            Does("Break all twelve", () => Break(twelve));
            Does("Break your own", () => Break(own));
        }

        void Break(Recut all) { foreach (var one in all.All) one.Break(one.transform.TransformPoint(new Vector3(0f, 0.9f, -0.2f)), transform.forward * Push); }

        static Vector3 Place(int i) => i < 6 ? new Vector3(Left + i * Apart, 0.4f, -0.6f) : new Vector3(Left + (i - 6) * Apart, Ledge, 2.6f);

        BreakableObject Slab(Vector3 size, FracturePattern pattern, int pieces, int seed)
        {
            bool bricks = pattern == FracturePattern.Bricks;
            var made = Stock.Block(size, bricks ? "Brick" : "Stone", "Concrete", bricks ? "BrickInside" : "StoneInside", one =>
            {
                (one.pieces, one.seed, one.holdTogether, one.ownStyle, one.style.pattern) = (pieces, seed, false, true, pattern);
                one.style.axisMode = pattern is FracturePattern.Radial or FracturePattern.Hexagon ? AxisMode.Thinnest : AxisMode.Fixed;
            });
            if (bricks) made.bricks = joints.Make();
            else made.inside = face;
            // (These two follow marks of one's own: points, and planes.)
            if (pattern == FracturePattern.Custom) for (int i = 0; i < 46; i++) made.points.Add(Vector3.up * (size.y / 2f) + Vector3.Scale(Spiral(i), new Vector3(size.x, size.y, 0f)));
            if (pattern == FracturePattern.Slices) for (int i = 0; i < 7; i++) made.slices.Add(new Pose(Vector3.up * (size.y * (0.14f + i * 0.12f)), Quaternion.Euler(0f, 0f, 28.6f - i * 9.2f)));
            return made;
        }

        static Vector3 Spiral(int i) => new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), 0f) * (0.085f * Mathf.Sqrt(i));

        void OnDestroy() => Destroy(face);
    }
}
