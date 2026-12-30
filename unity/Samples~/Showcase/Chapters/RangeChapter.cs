using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// The shooting range, walked through in the first person: a stand for each material, and a brick house behind them. Nothing here is told what to do
    /// with which gun: that follows from the material and the blow.
    /// </summary>
    public sealed partial class RangeChapter : Chapter
    {
        const float Off = 13.5f, Between = 24f, Bend = 0.4f;     // m, degrees, m

        static readonly string[] boxes = { "b5431f", "2a4a63", "d9d2c2", "4a4d52" };

        Walker walker;
        BakedBuilding house;

        /// <inheritdoc />
        internal override Walker Walker => walker;

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Rifle", "Cannon", "Grenade" };

        /// <inheritdoc />
        internal override string Status => $"{RuptureMarks.Count} marks{Ahead()}";

        /// <inheritdoc />
        private protected override void Build()
        {
            for (int i = 0; i < stands.Length; i++)
            {
                var turn = Quaternion.Euler(0f, (i - (stands.Length - 1) / 2f) * Between, 0f);
                var on = Booth.Put(transform, new Pose(Vector3.forward * RangeHall.Line + turn * Vector3.forward * Off, turn), stands[i].Name, stands[i].Says);
                Furnish(i, on);
            }

            house = Raise("Range house", new Vector3(0f, 0f, 13.5f));
            Offer("House", house, "largeToSmall", "safety", "raggedBreak", "strain", "bending");
            Offer("Bullet marks", Common.Marks, "size", "most", "widest", "slowest");
            Sides();
            walker = Walker.Put(transform, Vector3.forward * RangeHall.Line);
            walker.Stepped += hard => Common.Sounds.Play("step", walker.transform.position, 0.1f + 0.14f * hard, 0.12f);
            walker.gameObject.SetActive(false);
            Does("Back to the line", walker.Home);
            Does("Take the marks away", RuptureMarks.Clear);
        }

        /// <inheritdoc />
        internal override void Enter()
        {
            walker.gameObject.SetActive(true);
            walker.Home();
        }

        /// <inheritdoc />
        internal override void Leave() => walker.gameObject.SetActive(false);

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            if (walker.isActiveAndEnabled) walker.MakeRoom();
        }

        // What is in the middle of the view.
        string Ahead()
        {
            var from = walker.Sight;
            if (!Physics.Raycast(from.position, from.forward, out var hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return "";
            if (hit.collider.GetComponentInParent<BreakableObject>() is { } thing && thing.material) return $"\nAhead: {thing.material.name}";
            if (hit.collider.GetComponentInParent<DentableObject>()) return "\nAhead: Steel, which only dents";
            return BakedBuilding.Of(hit.collider) ? $"\nAhead: the house, {house.StandingShare:P0} of it standing" : "";
        }

        // Containers along both sides, stacked: what misses strikes them, and leaves its dents.
        void Sides()
        {
            var paints = boxes.Select(one => Paints.Steel(Style.Hex(one), 0.6f)).ToArray();
            var shape = ContainerMesh.Make(Steelwork.Long);
            var all = new List<DentableObject>();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    // (Four on the floor, three on them, none quite in line.)
                    bool above = i > 3;
                    var at = new Vector3(side * (18f + Bend * ((i * 7 + side) % 3)), above ? Steelwork.Long.y : 0f, above ? -7.6f + (i - 4) * 6.5f : -10.6f + i * 6.4f);
                    all.Add(Steelwork.Container(transform, new Pose(at, Quaternion.Euler(0f, side * -90f + (i * 5 % 3 - 1), 0f)), shape, Steelwork.Long, paints[(i * 3 + side + 1) % paints.Length]));
                }

            Offer("Containers", all, Steelwork.First);
        }
    }
}
