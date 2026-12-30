using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// The testing hall: a bay for a chapter each, along both long walls, an aisle between them, and a crane over it all. Behind the door in
    /// its east end is the shooting range. Nothing of it breaks. It is put up as the demo starts.
    /// </summary>
    public sealed class Hall : MonoBehaviour
    {
        /// <summary>The hall's ends, along X, and its size, m.</summary>
        internal const float West = -84f, East = 84f, Deep = 76f, High = 25f;

        /// <summary>The far end of the shooting range, which begins where the hall ends, m.</summary>
        internal const float Far = 132f;

        /// <summary>The door between them, m.</summary>
        internal const float DoorWide = 12f, DoorHigh = 9f;

        /// <summary>A bay's size, m.</summary>
        internal const float BayWide = 18f, BayDeep = 20f;

        /// <summary>How many bays stand along a wall.</summary>
        const int Along = 7;

        /// <summary>How many bays there are.</summary>
        internal const int Bays = 2 * Along;

        const float Wide = Far - West, Middle = (Far + West) / 2f, Pitch = 23f, Row = 19f, LowWall = 5f, Frame = 12f;

        HallMesh floor, wall, sheet, steel, orange, roof, lamps, blocks, cream, worn, bare;

        /// <summary>Where a bay is: its middle on the floor, turned so that its front (-Z) faces the aisle.</summary>
        /// <param name="bay">Which, from 0; the first ones stand along the back wall from left to right, the others across from them.</param>
        internal static Pose Bay(int bay)
        {
            float along = (bay % Along - (Along - 1) / 2f) * Pitch;
            return bay >= Along ? new Pose(new Vector3(-along, 0f, -Row), Quaternion.Euler(0f, 180f, 0f)) : new Pose(new Vector3(along, 0f, Row), Quaternion.identity);
        }

        /// <summary>The middle of the shooting range, turned so that its front faces the door.</summary>
        internal static Pose Range => new(new Vector3((East + Far) / 2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));

        /// <summary>Where a chapter is played. (The last bay is a store; the chapter after those in the bays has the range.)</summary>
        /// <param name="chapter">Which, from 0.</param>
        internal static Pose Of(int chapter) => chapter < Bays - 1 ? Bay(chapter) : Range;

        /// <summary>The room a place is in: the hall, or the range behind it.</summary>
        /// <param name="x">Where along the hall.</param>
        internal static (float West, float East) Room(float x) => x < East ? (West, East) : (East, Far);

        /// <summary>Puts it up.</summary>
        internal void Build()
        {
            (floor, wall, sheet, steel, orange) = (new HallMesh("Floor"), new HallMesh("Wall"), new HallMesh("Sheet"), new HallMesh("Steel"), new HallMesh("Orange"));
            (roof, lamps, blocks, cream, worn) = (new HallMesh("Roof"), new HallMesh("Lamp"), new HallMesh("Block"), new HallMesh("Cream"), new HallMesh("Worn"));
            bare = new HallMesh("Steel");
            Shell();
            Bones();
            Lamps();
            Crane();
            for (int i = 0; i < Bays; i++) Mark(i);
            var props = new HallProps(this, blocks, steel, orange, worn, cream);
            props.Place();
            new RangeHall(this, props, blocks, orange, cream).Place();
            new Gate(this, blocks, steel, orange, worn, wall, bare).Place();
            foreach (var one in new[] { wall, steel, orange, blocks, worn }) one.Finish(transform);
            // (The shadows of ribs 9 cm deep would only crawl.)
            foreach (var one in new[] { floor, roof, sheet, lamps, cream, bare }) one.Finish(transform, false);
        }

        void Shell()
        {
            floor.Box(new Vector3(Middle, -0.05f, 0f), new Vector3(Wide, 0.1f, Deep));
            Solid(new Vector3(Middle, -1f, 0f), new Vector3(Wide + 40f, 2f, Deep + 40f));
            foreach (var (at, size) in Gate.Roof()) roof.Box(new Vector3(at.x, High + 0.1f, at.y), new Vector3(size.x, 0.2f, size.y));
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (var (from, to, low) in Stretches(side > 0)) Long(from, to, low, side);
            }

            Across(West, -1f, false);
            Across(East, 1f, true);
            Across(Far, 1f, false);
            Solid(new Vector3(West - 1f, High / 2f, 0f), new Vector3(2f, High, Deep + 4f));
            Solid(new Vector3(Far + 1f, High / 2f, 0f), new Vector3(2f, High, Deep + 4f));
            foreach (var (from, to, low) in Beside(true)) Solid(new Vector3(East, (low + High) / 2f, (from + to) / 2f), new Vector3(0.4f, High - low, to - from));
        }

        // The stretches of a wall along the hall, and how high up each begins. The one behind the first row of bays has the gate.
        static IEnumerable<(float From, float To, float Low)> Stretches(bool gate)
            => gate ? new[] { (West, Gate.From, 0f), (Gate.From, Gate.To, Gate.High), (Gate.To, Far, 0f) } : new[] { (West, Far, 0f) };

        void Long(float from, float to, float low, int side)
        {
            float z = side * Deep / 2f, middle = (from + to) / 2f, wide = to - from, foot = Mathf.Max(low, LowWall), rest = High - foot;
            sheet.Box(new Vector3(middle, foot + rest / 2f, z + side * 0.1f), new Vector3(wide, rest, 0.2f));
            // (The sheet is corrugated: a rib each 0.6 m.)
            for (float at = from + 0.3f; at < to; at += 0.6f) sheet.Box(new Vector3(at, foot + rest / 2f + 0.15f, z - side * 0.04f), new Vector3(0.22f, rest - 0.3f, 0.09f));
            Solid(new Vector3(middle, (low + High) / 2f, z + side), new Vector3(wide, High - low, 2f));
            if (low > 0f) return;
            wall.Box(new Vector3(middle, LowWall / 2f, z), new Vector3(wide, LowWall, 0.4f));
            orange.Box(new Vector3(middle, LowWall + 0.1f, z - side * 0.2f), new Vector3(wide, 0.3f, 0.12f));
        }

        // A wall from side to side. The one with the door in it is seen from both sides.
        void Across(float x, float side, bool door)
        {
            void Part(HallMesh of, float at, float thick, float low, float high)
            {
                foreach (var (from, to, foot) in Beside(door))
                {
                    float least = Mathf.Max(low, foot);
                    if (high > least) of.Box(new Vector3(at, (least + high) / 2f, (from + to) / 2f), new Vector3(thick, high - least, to - from));
                }
            }

            Part(wall, x, 0.4f, 0f, LowWall);
            Part(sheet, x + side * 0.1f, 0.2f, LowWall, High);
            for (int at = 0; at < (door ? 2 : 1); at++) Face(at == 0 ? -side : side, at > 0);

            // (On its outside the sheet lies farther out than the wall.)
            void Face(float face, bool outside)
            {
                Part(orange, x + face * 0.2f, 0.12f, LowWall - 0.05f, LowWall + 0.25f);
                float ribs = x + face * (outside ? 0.24f : 0.04f);
                for (float at = -Deep / 2f + 0.3f; at < Deep / 2f; at += 0.6f)
                {
                    float low = door && Mathf.Abs(at) < DoorWide / 2f ? DoorHigh : LowWall + 0.3f;
                    sheet.Box(new Vector3(ribs, (low + High) / 2f, at), new Vector3(0.09f, High - low, 0.22f));
                }
            }
        }

        // The stretches of such a wall, along Z, and how high up each begins.
        static IEnumerable<(float From, float To, float Low)> Beside(bool door)
        {
            const float end = Deep / 2f, half = DoorWide / 2f;
            return door ? new[] { (-end, -half, 0f), (-half, half, DoorHigh), (half, end, 0f) } : new[] { (-end, end, 0f) };
        }

        // Columns along the walls, and a truss from each to the one across.
        void Bones()
        {
            const float top = High - 0.2f, low = High - 2.6f, end = Deep / 2f;
            const int fields = 18;
            for (float x = West; x <= Far + 0.1f; x += Frame)
            {
                foreach (float z in new[] { -end + 0.6f, end - 0.6f })
                {
                    if (z > 0f && x is > Gate.From and < Gate.To) continue;
                    steel.Beam(new Vector3(x, 0f, z), new Vector3(x, High, z), 0.5f, 0.8f);
                    steel.Box(new Vector3(x, 0.03f, z), new Vector3(0.9f, 0.06f, 1.1f));
                    Solid(new Vector3(x, High / 2f, z), new Vector3(0.5f, High, 0.8f), "Steel");
                }

                var truss = Gate.IsOpen(x, 0f) ? bare : steel;
                truss.Beam(new Vector3(x, top, -end), new Vector3(x, top, end), 0.4f, 0.4f);
                truss.Beam(new Vector3(x, low, -end), new Vector3(x, low, end), 0.3f, 0.3f);
                for (int k = 0; k < fields; k++)
                {
                    float z = -end + k * Deep / fields, next = z + Deep / fields;
                    bool falls = k % 2 == 1;
                    truss.Beam(new Vector3(x, falls ? top : low, z), new Vector3(x, falls ? low : top, next), 0.14f, 0.14f);
                }
            }

            for (float z = -end + 4f; z < end; z += 8.5f)
                foreach (var (from, to) in Gate.Rails(z)) steel.Beam(new Vector3(from, High, z), new Vector3(to, High, z), 0.2f, 0.3f);
        }

        void Lamps()
        {
            for (float x = West + Frame / 2f; x < Far; x += Frame)
                foreach (float z in new[] { -28f, -14f, 0f, 14f, 28f })
                {
                    if (Gate.IsOpen(x, z)) continue;
                    steel.Box(new Vector3(x, High - 2.9f, z), new Vector3(0.7f, 0.2f, 9f));
                    lamps.Box(new Vector3(x, High - 3.02f, z), new Vector3(0.5f, 0.06f, 8.8f));
                    foreach (float end in new[] { -4f, 4f }) steel.Box(new Vector3(x, High - 1.5f, z + end), new Vector3(0.03f, 2.8f, 0.03f));
                }
        }

        // It runs along the hall on two rails.
        void Crane()
        {
            const float rail = High - 4.6f, at = 23f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (Deep / 2f - 1.7f);
                steel.Beam(new Vector3(West, rail, z), new Vector3(East, rail, z), 0.5f, 0.8f);
                orange.Box(new Vector3(at, rail + 0.75f, z), new Vector3(4.6f, 0.7f, 0.6f));
            }

            foreach (float x in new[] { at - 1f, at + 1f }) orange.Box(new Vector3(x, rail + 1.5f, 0f), new Vector3(0.55f, 1.1f, Deep - 3f));
            steel.Box(new Vector3(at, rail + 2.4f, -2f), new Vector3(3f, 0.7f, 2.4f));
            worn.Box(new Vector3(at, rail + 2.2f, -2f), new Vector3(1.2f, 0.9f, 1.8f));
            steel.Box(new Vector3(at, rail - 1.2f, -2f), new Vector3(0.06f, 5.4f, 0.06f));
            orange.Box(new Vector3(at, rail - 4.1f, -2f), new Vector3(0.7f, 0.9f, 0.35f));
            for (int side = -1; side <= 1; side += 2)
                Words.Say(transform, "RUPTURE  20 t", new Pose(new Vector3(at + side * 1.29f, rail + 1.5f, side * 14f), Quaternion.Euler(0f, side * -90f, 0f)), 0.75f, Style.Cream);
        }

        // The tape round a bay, its number and name on the floor before it and on the wall behind it.
        void Mark(int bay)
        {
            var place = Bay(bay);
            void Tape(float x, float z, float wide, float deep, HallMesh of) => of.Box(new Pose(place.At(new Vector3(x, 0.004f, z)), place.rotation), new Vector3(wide, 0.008f, deep));
            for (int side = -1; side <= 1; side += 2)
            {
                Tape(side * BayWide / 2f, 0f, 0.18f, BayDeep, orange);
                Tape(0f, side * BayDeep / 2f, BayWide + 0.18f, 0.18f, orange);
            }

            // (A scale along the front, a mark each metre.)
            for (int i = 0; i <= (int)BayWide; i++) Tape(i - BayWide / 2f, -BayDeep / 2f - (i % 5 == 0 ? 0.45f : 0.3f), 0.05f, i % 5 == 0 ? 0.6f : 0.3f, cream);
            if (bay == Bays - 1) return;
            string name = Chapters.All[bay].Name.ToUpperInvariant(), number = $"{bay + 1:00}";
            var flat = place.rotation * Quaternion.Euler(90f, 0f, 0f);
            Words.Say(transform, number, new Pose(place.At(new Vector3(-7.1f, 0.012f, -BayDeep / 2f - 2.4f)), flat), 2.6f, Style.Cream);
            Words.Say(transform, name, new Pose(place.At(new Vector3(-5.2f, 0.012f, -BayDeep / 2f - 2.65f)), flat), 1.6f, Style.Cream, true);
            if (bay == Gate.Bay) return;
            const float back = Deep / 2f - Row - 0.32f;
            Words.Say(transform, number, new Pose(place.At(new Vector3(-6f, 15.2f, back)), place.rotation), 6.5f, Style.Ink);
            Words.Say(transform, name, new Pose(place.At(new Vector3(-9.2f, 9.4f, back)), place.rotation), 1.9f, Style.Orange, true);
        }

        /// <summary>Something that stops what flies about, and never breaks.</summary>
        /// <param name="at">Its middle.</param>
        /// <param name="size">Its size.</param>
        /// <param name="look">What it is made of, for what a shot throws up.</param>
        internal void Solid(Vector3 at, Vector3 size, string look = "Solid") => Solid(new Pose(at, Quaternion.identity), size, look);

        /// <summary>The same, turned.</summary>
        internal void Solid(Pose at, Vector3 size, string look = "Solid")
        {
            var one = new GameObject(look);
            one.transform.SetParent(transform, false);
            one.transform.SetLocalPositionAndRotation(at.position, at.rotation);
            one.AddComponent<BoxCollider>().size = size;
        }
    }
}
