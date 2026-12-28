using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What does not break yet shows what it went through: five panels to shoot at, and steel that dents and bends.</summary>
    public sealed class MarksChapter : Chapter
    {
        const float Foot = 0.35f, Wide = 1.9f, High = 2.3f, Apart = 2.25f, Left = -7.4f;       // m
        const int Shots = 9;

        static readonly string[] matters = { "Concrete", "Brick", "Timber", "Steel", "Glass" };
        static readonly string[] looks = { "Concrete", "Brick", "Timber", "Iron", "Glass" }, insides = { "Broken", "BrickInside", "Timber", "Iron", "Glass" };
        static readonly float[] thick = { 0.24f, 0.24f, 0.12f, 0.03f, 0.024f };
        static readonly int[] pieces = { 110, 130, 80, 40, 60 };

        readonly System.Random dice = new(11);
        DentableObject[] dented;

        /// <inheritdoc />
        internal override View View => new(new Vector3(0.6f, 2f, 0f), -10f, 6f, 21.5f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Rifle", "Ball", "Rocket", "Charge", "Touch" };

        /// <inheritdoc />
        internal override string Status => $"{RuptureMarks.Count} bullet marks, {dented.Sum(one => one.Dents)} dents";

        /// <inheritdoc />
        private protected override void Build()
        {
            Offer("Bullet marks", Common.Marks, "size", "most", "widest", "slowest");
            Panels();
            Container(new Pose(new Vector3(6.4f, 0f, 3.2f), Quaternion.Euler(0f, -24f, 0f)));
            Drums(new Vector3(5.2f, 0f, -1.6f));
            Lamp(new Vector3(8f, 0f, -1.4f));
            dented = GetComponentsInChildren<DentableObject>();
            Does("A burst in every panel", Burst);
            Does("Take the marks away", RuptureMarks.Clear);
            Does("Take the dents out", () => DentableObject.RestoreAll());
        }

        void Panels()
        {
            Stock.Plinth(transform, new Vector3(Left + 2f * Apart, 0f, 0f), new Vector3(5f * Apart + 0.4f, Foot, 1.4f));
            for (int i = 0; i <= 5; i++) Stock.Solid(transform, new Vector3(Left + (i - 0.5f) * Apart, Foot + 1.25f, 0f), new Vector3(0.14f, 2.5f, 0.3f), "Steel");
            for (int i = 0; i < 5; i++)
            {
                Stock.Solid(transform, new Vector3(Left + i * Apart, Foot + High + 0.11f, 0f), new Vector3(Apart - 0.14f, 0.14f, 0.3f), "Steel");
                Stock.Name(transform, matters[i], new Vector3(Left + i * Apart, Foot * 0.42f, -0.71f), 0.15f, Style.Ink);
            }

            Breaks("Panels", Panel, Enumerable.Range(0, 5).Select(i => new Vector3(Left + i * Apart, Foot, 0f)).ToArray(), "showCracks", "showDents", "toughness", "damageAddsUp", "holdTogether");
        }

        static BreakableObject Panel(int which) => Stock.Block(new Vector3(Wide, High, thick[which]), looks[which], matters[which], insides[which], one =>
        {
            (one.pieces, one.seed) = (pieces[which], which + 1);
            if (which is not (1 or 2 or 4)) return;
            one.ownStyle = true;
            one.style.pattern = which == 1 ? FracturePattern.Bricks : which == 2 ? FracturePattern.Splinters : FracturePattern.Radial;
            if (which == 4) one.style.axisMode = AxisMode.Thinnest;
        });

        // Nine shots in each, scattered as from the hip.
        void Burst()
        {
            for (int i = 0; i < 5; i++)
                for (int shot = 0; shot < Shots; shot++)
                {
                    var at = new Vector3(Left + i * Apart + Between(-0.75f, 0.75f), Foot + Between(0.4f, 1.95f), 0f);
                    Vector3 from = transform.TransformPoint(at + new Vector3(0.6f, 0.2f, -6f)), to = transform.TransformPoint(at + Vector3.forward);
                    if (Physics.Raycast(from, to - from, out var met, Vector3.Distance(from, to), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) RuptureMarks.Leave(met);
                }
        }

        float Between(float low, float high) => Mathf.Lerp(low, high, (float)dice.NextDouble());

        // Three, two and one, of three colours.
        void Drums(Vector3 at)
        {
            var paints = new[] { Paints.Steel(Style.Orange, 0.45f), Paints.Steel(Style.Hex("2a4a63"), 0.45f), Paints.Steel(Style.Hex("d9d2c2"), 0.5f) };
            var all = new List<DentableObject>();
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row; i++) all.Add(Steelwork.Drum(transform, at + new Vector3((i - (2 - row) / 2f) * 0.66f, row * 0.885f, 0f), paints[all.Count % 3]));
            Offer("Drums", all, Steelwork.First);
        }

        void Container(Pose at) => Offer("Container", Steelwork.Container(transform, at, ContainerMesh.Make(Steelwork.Short), Steelwork.Short, Paints.Steel(Style.Hex("b5431f"), 0.6f)), Steelwork.First);

        void Lamp(Vector3 at)
        {
            var post = Made.Of<CapsuleCollider>(transform, "Lamp post", at);
            (post.radius, post.height, post.center) = (0.09f, 5.4f, Vector3.up * 2.7f);
            new Shape().Turn(Paints.Steel(Style.Hex("2c2f34"), 0.5f), new Vector3[] { new(0f, 0f), new(0f, 0.2f), new(0.04f, 0.2f), new(0.04f, 0.11f), new(0.9f, 0.11f), new(0.94f, 0.085f), new(5.4f, 0.055f), new(5.4f, 0f) }, 24).On(post.gameObject);
            Stock.Solid(transform, at + new Vector3(-0.42f, 5.42f, 0f), new Vector3(1f, 0.06f, 0.07f), "Steel");
            Stock.Solid(transform, at + new Vector3(-0.95f, 5.38f, 0f), new Vector3(0.6f, 0.1f, 0.24f), "Steel");
            Stock.Shown(transform, new Pose(at + new Vector3(-0.95f, 5.325f, 0f), Quaternion.identity), new Vector3(0.5f, 0.02f, 0.18f), "Lamp");
            Offer("Lamp post", Steelwork.Dents(post.gameObject, 4f), Steelwork.First);
        }
    }
}
