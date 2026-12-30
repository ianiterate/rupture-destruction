using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Single things that break: a column that takes three blows, a vase, crates, a sign that hangs, and a mast that sways on its bones.</summary>
    public sealed class BreakChapter : Chapter
    {
        const float Floor = 0.35f, Push = 5f;       // m, m/s

        // (Of its own, so that nothing else in the hall changes with it.)
        RuptureMaterial stone;
        Recut[] things;
        Recut column;

        /// <inheritdoc />
        internal override View View => new(new Vector3(-0.8f, 2.3f, 0f), -8f, 4.5f, 20.5f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Ball", "Rifle", "Rocket", "Laser", "Saw", "Charge", "Touch" };

        IEnumerable<BreakableObject> Things => things.SelectMany(one => one.All);

        /// <inheritdoc />
        internal override string Status
        {
            get
            {
                int whole = Things.Count(one => !one.IsBroken), all = Things.Count();
                var first = column.All.First();
                return $"{whole} of {all} whole" + (!first.IsBroken && first.DamageShare > 0f ? $", the column {first.DamageShare:P0} damaged" : "");
            }
        }

        /// <inheritdoc />
        private protected override void Build()
        {
            stone = Matters.Own("Concrete", "Stone of the column");
            Stock.Plinth(transform, Vector3.zero, new Vector3(15.6f, Floor, 5f));
            column = Breaks("Column", Column, new Vector3(-6.2f, Floor, 0f), "pieces", "toughness", "breakAgain", "damageAddsUp", "pieceLife", "pieceEnd", "seed");
            Offer("Its material", column, _ => stone, "tensile", "shatterEnergy", "density", "style.pattern", "style.cellSize");
            Stock.Plinth(transform, new Vector3(-3.9f, Floor, -0.3f), new Vector3(0.9f, 1f, 0.9f), "Vase");
            Breaks("Vase", Vase, new Vector3(-3.9f, Floor + 1f, -0.3f), "pieces", "style.pattern", "openSpeed", "holdTogether", "unevenness", "seed");
            Breaks("Crates", i => Stock.Crate(1.1f, i + 1), new Vector3[] { new(-2f, Floor, 0f), new(-0.8f, Floor, -0.12f), new(-1.45f, Floor + 1.1f, -0.05f) }, "pieces", "style.pattern", "toughness", "holdTogether", "style.axis", "style.strength");
            Hang(new Vector3(2.4f, Floor, 0f));
            Breaks("Swaying mast", () => Sway.Mast(Stores.Look("StoneInside")), new Vector3(6.1f, Floor, 0f), "pieces", "followBones", "skinnedCut", "holdTogether", "seed");
            things = GetComponentsInChildren<Recut>();
            Does("Break all of it", () => { foreach (var one in Things) one.Break(Middle(one), transform.forward * Push); });
            Does("Hit each, a third of what it takes", () => { foreach (var one in Things.Where(one => !one.IsBroken)) one.ApplyDamage(one.BreakEnergy * 0.34f, Middle(one), transform.forward * Push); });
        }

        static Vector3 Middle(BreakableObject one) => one.transform.position + Vector3.up * 1.6f;

        BreakableObject Column()
        {
            var made = Stock.Column();
            (made.material, made.damageAddsUp) = (stone, true);
            return made;
        }

        static BreakableObject Vase()
        {
            var made = Stock.Breaks("Vase", new Shape().Turn(Paints.Plain(Style.Hex("17385c"), 0.12f), Stock.Vase, 64), "Glass", Paints.Plain(Style.Hex("9e6649"), 0.95f), one =>
            {
                (one.pieces, one.holdTogether, one.ownStyle) = (70, false, true);
                one.style.pattern = FracturePattern.Voronoi;
            });
            Stock.Hull(made, Stock.Vase);
            Stock.Loosen(made);
            return made;
        }

        // A sign that hangs from a gantry: what is held is its upper edge, and its letters are decoration that goes along with the pieces.
        void Hang(Vector3 at)
        {
            const float wide = 3f, high = 1.5f, foot = 1.45f, post = 0.16f, top = foot + high + 0.22f;
            foreach (float side in new[] { -1f, 1f })
            {
                Stock.Solid(transform, at + new Vector3(side * (wide / 2f + 0.25f), (top + post) / 2f, 0f), new Vector3(post, top + post, post), "Steel");
                Stock.Solid(transform, at + new Vector3(side * wide * 0.36f, top - 0.16f, 0f), new Vector3(0.07f, 0.32f, 0.2f), "Orange");
            }

            Stock.Solid(transform, at + new Vector3(0f, top + post / 2f, 0f), new Vector3(wide + 0.5f - post, post, post), "Steel");
            var sign = Breaks("Hanging sign", () => Sign(new Vector3(wide, high, 0.12f)), at + Vector3.up * foot, "pieces", "holdTogether", "toughness", "seed", "style.pattern");
            Offer("What holds it", sign, one => one.GetComponentInChildren<RuptureFoundation>(true), "size", "centre");
            Offer("Its letters", sign, one => one.GetComponentInChildren<BreakableDecoration>(true), "wholeBelow");
        }

        static BreakableObject Sign(Vector3 size)
        {
            var made = Stock.Block(size, "Concrete", "Concrete", "StoneInside", one => one.pieces = 90);
            var letters = Made.Place(made.transform, "Letters", new Vector3(0f, size.y / 2f, -size.z / 2f - 0.022f)).gameObject;
            letters.AddComponent<MeshFilter>().sharedMesh = Stores.Get<Mesh>("Letters");
            letters.AddComponent<MeshRenderer>().sharedMaterial = Stores.Look("Orange");
            letters.AddComponent<BreakableDecoration>();
            Made.Of<RuptureFoundation>(made.transform, "Held", Vector3.up * (size.y - 0.1f)).size = new Vector3(size.x + 0.2f, 0.3f, size.z + 0.2f);
            return made;
        }

        void OnDestroy() => Destroy(stone);
    }
}
