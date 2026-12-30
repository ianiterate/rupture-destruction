using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Heat: a fire under a frame of steel that carries less the hotter it gets, and steel that sags and melts.</summary>
    public sealed class FireChapter : Chapter
    {
        static readonly Vector3 singles = new(-12.4f, 0f, -5f);     // where the things in front stand

        readonly List<Torch> torches = new();
        BakedBuilding frame;
        Torch fire;

        /// <inheritdoc />
        internal override View View => new(new Vector3(1.6f, 5.4f, -1f), -24f, 1f, 31f);

        /// <inheritdoc />
        internal override IReadOnlyList<string> Tools { get; } = new[] { "Flame", "Laser", "Ball", "Rifle" };

        /// <inheritdoc />
        internal override string Status => $"The frame is {frame.Hottest:0} °C at its hottest, {frame.StandingShare:P0} of it stands";

        /// <inheritdoc />
        private protected override void Build()
        {
            frame = Raise("Steel frame", new Vector3(0f, 0f, 4.6f));
            fire = Put(3.4f, new Vector3(-1f, 1f, 1.6f), 1150f, 7.5f, 0.8f);
            Offer("Steel frame", frame, "safety", "strain", "bending", "giveWayTime", "bendingSafety", "showDents");
            Offer("Fire", fire.Heat, "temperature", "radius", "speed");
            Singles();
            Does("Light the fire", () => fire.Burns = true);
            Does("Heat the steel in front", () => { foreach (var one in torches) one.Burns = true; });
            Does("Put the fires out", PutOut);
        }

        // A beam with a weight on it, a bracket on a wall, a column and a ball, each with a torch.
        void Singles()
        {
            foreach (float x in new[] { 3.4f, 8.6f }) Stock.Solid(transform, singles + new Vector3(x, 1.1f, 0f), new Vector3(0.5f, 2.2f, 0.6f), "Concrete");
            Stock.Solid(transform, singles + new Vector3(11f, 1.75f, 0f), new Vector3(0.5f, 3.5f, 2.4f), "Concrete");
            var weight = Loose.Put(transform, "Load", singles + new Vector3(6f, 2.89f, 0f), 1800f);
            weight.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 0.9f;
            new Shape().Box(Stores.Look("Paint"), Vector3.zero, Vector3.one * 0.9f).On(weight.gameObject);
            var column = Soft("Column", new Vector3(17f, 0f, 0f), new Shape().Turn(Stores.Look("Iron"), Stock.Pillar, 80), 20);
            Stock.Hull(column, Stock.Pillar, 16);
            var ball = Soft("Ball", new Vector3(20.5f, 0.8f, 0f), new Shape().Turn(Stores.Look("Iron"), Stock.Ball(0.8f, 32), 64), 14);
            ball.gameObject.AddComponent<SphereCollider>().radius = 0.8f;
            var steel = new[] { Bar("Beam", new Vector3(6f, 2.32f, 0f), new Vector3(6f, 0.24f, 0.4f), 24), Bar("Bracket", new Vector3(12.65f, 2.8f, 0f), new Vector3(3f, 0.2f, 0.3f), 20), column, ball };
            foreach (var (at, heat, radius, speed) in new[] { (new Vector3(6f, 2.1f, 0f), 1300f, 2f, 1f), (new Vector3(12.2f, 2.8f, 0f), 1250f, 1.6f, 1f), (new Vector3(16.15f, 0.9f, -0.4f), 2300f, 2.4f, 1.4f), (new Vector3(21.2f, 1.5f, -0.6f), 2300f, 1.9f, 1.4f) })
                torches.Add(Put(0.7f, singles + at, heat, radius, speed));
            Offer("Single steel", steel, "load", "flow", "heldBy", "coolTime", "detail", "drops", "glow", "glowLight", "material");
            Offer("Torches", torches.Select(one => one.Heat).ToArray(), "temperature", "radius", "speed");
        }

        MeltableObject Bar(string name, Vector3 at, Vector3 size, int detail)
        {
            var made = Soft(name, at, new Shape().Box(Stores.Look("Iron"), Vector3.zero, size), detail);
            made.gameObject.AddComponent<BoxCollider>().size = size;
            return made;
        }

        MeltableObject Soft(string name, Vector3 at, Shape shape, int detail)
        {
            var place = Made.Place(transform, name, singles + at).gameObject;
            shape.On(place);
            var made = place.AddComponent<MeltableObject>();
            made.detail = detail;
            return made;
        }

        Torch Put(float wide, Vector3 at, float temperature, float radius, float speed)
        {
            var made = Torch.Put(transform, at, wide);
            (made.Heat.temperature, made.Heat.radius, made.Heat.speed) = (temperature, radius, speed);
            return made;
        }

        void PutOut()
        {
            fire.Burns = false;
            foreach (var one in torches) one.Burns = false;
        }

        /// <inheritdoc />
        internal override void Leave() => PutOut();

        /// <inheritdoc />
        internal override void Restore()
        {
            base.Restore();
            PutOut();
        }
    }
}
