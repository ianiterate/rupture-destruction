using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>
    /// Where the hall is open: over the bay of the buildings its roof is slid aside, and behind it the great gate is up. Daylight comes in there, and
    /// one sees the yard, and the town behind it.
    /// </summary>
    sealed class Gate
    {
        /// <summary>The bay it is at, from 0.</summary>
        internal const int Bay = 6;

        /// <summary>The gate's ends, along X, and how high it is, m.</summary>
        internal const float From = 57.5f, To = 81.5f, High = 19.6f;

        /// <summary>Where the light comes from.</summary>
        internal static readonly Vector3 Sun = new Vector3(-0.42f, 0.66f, -0.62f).normalized;

        // The opening in the roof; the yard, which ends at a wall; how far off the town is drawn, m.
        const float Left = 38f, Right = 82f, Front = -24f, Back = 32f, YardWest = 20f, YardEast = 131f, YardEnd = 57f, Off = 240f;

        readonly Hall hall;
        readonly HallMesh blocks, steel, orange, worn, wall, bare;

        /// <summary>Initializes a new instance of the <see cref="Gate"/> class.</summary>
        internal Gate(Hall hall, HallMesh blocks, HallMesh steel, HallMesh orange, HallMesh worn, HallMesh wall, HallMesh bare)
            => (this.hall, this.blocks, this.steel, this.orange, this.worn, this.wall, this.bare) = (hall, blocks, steel, orange, worn, wall, bare);

        /// <summary>Is the roof open here?</summary>
        internal static bool IsOpen(float x, float z) => x is > Left and < Right && z is > Front and < Back;

        /// <summary>The parts of the roof that are there: their middles, and their sizes along X and Z.</summary>
        internal static IEnumerable<(Vector2 At, Vector2 Size)> Roof()
        {
            const float end = Hall.Deep / 2f;
            foreach (var (west, east, from, to) in new[] { (Hall.West, Left, -end, end), (Right, Hall.Far, -end, end), (Left, Right, -end, Front), (Left, Right, Back, end) })
                yield return (new Vector2((west + east) / 2f, (from + to) / 2f), new Vector2(east - west, to - from));
        }

        /// <summary>The stretches of a rafter along the hall that lie under the roof.</summary>
        /// <param name="z">Where it runs.</param>
        internal static IEnumerable<(float From, float To)> Rails(float z) => z is > Front and < Back ? new[] { (Hall.West, Left), (Right, Hall.Far) } : new[] { (Hall.West, Hall.Far) };

        /// <summary>Puts all of it up.</summary>
        internal void Place()
        {
            Rafters();
            Kerb();
            Frame();
            Yard();
            Kept();
            Shade();
            Town();
            Breeze();
        }

        // The steel in the opening. It casts no shadow: it would lie across the house as heavy bars.
        void Rafters()
        {
            for (float z = -Hall.Deep / 2f + 4f; z < Hall.Deep / 2f; z += 8.5f)
                if (z is > Front and < Back) bare.Beam(new Vector3(Left, Hall.High, z), new Vector3(Right, Hall.High, z), 0.2f, 0.3f);
        }

        // What closes the edge of the opening in the roof.
        void Kerb()
        {
            const float at = Hall.High + 0.35f;
            foreach (float z in new[] { Front, Back }) orange.Box(new Vector3((Left + Right) / 2f, at, z), new Vector3(Right - Left + 0.3f, 0.7f, 0.3f));
            foreach (float x in new[] { Left, Right }) orange.Box(new Vector3(x, at, (Front + Back) / 2f), new Vector3(0.3f, 0.7f, Back - Front));
        }

        // The gate's frame, and its leaf, rolled up under the beam.
        void Frame()
        {
            const float z = Hall.Deep / 2f;
            foreach (float x in new[] { From, To })
            {
                steel.Beam(new Vector3(x, 0f, z - 0.5f), new Vector3(x, Hall.High, z - 0.5f), 0.7f, 1f);
                blocks.Box(new Vector3(x, 0.55f, z - 0.6f), new Vector3(1.1f, 1.1f, 1.4f));
                for (int i = 0; i < 7; i++) OneOf(i).Box(new Vector3(x, 1.4f + i * 0.6f, z - 0.5f), new Vector3(0.74f, 0.6f, 1.04f));
            }

            float middle = (From + To) / 2f, wide = To - From;
            orange.Box(new Vector3(middle, High + 0.35f, z - 0.3f), new Vector3(wide, 0.7f, 0.9f));
            for (int i = 0; i < 4; i++) worn.Box(new Vector3(middle, High - 0.2f - i * 0.36f, z + 0.12f), new Vector3(wide - 0.6f, 0.32f, 0.12f));
            Words.Say(hall.transform, "07", new Pose(new Vector3(From + 4.2f, High + 2.9f, z - 0.32f), Quaternion.identity), 2.9f, Style.Ink);
            Words.Say(hall.transform, "BUILDINGS", new Pose(new Vector3(From + 7.4f, High + 2.9f, z - 0.32f), Quaternion.identity), 1.9f, Style.Orange, true);
        }

        // Stripes: orange and dark in turns.
        HallMesh OneOf(int stripe) => stripe % 2 == 0 ? orange : steel;

        // Slabs of concrete before the gate, gravel beside them, and the wall round it.
        void Yard()
        {
            const float start = Hall.Deep / 2f + 0.2f;
            HallMesh slabs = new("Floor"), gravel = new("Gravel");
            for (float x = From - 6f; x < To + 6f; x += 6f)
                for (float z = start; z < YardEnd - 1f; z += 4.6f) slabs.Box(new Vector3(x + 3f, -0.06f, z + 2.3f), new Vector3(5.96f, 0.12f, 4.56f));
            gravel.Box(new Vector3((YardWest + YardEast) / 2f, -0.12f, (start + YardEnd) / 2f), new Vector3(YardEast - YardWest, 0.12f, YardEnd - start));
            foreach (var one in new[] { slabs, gravel }) one.Finish(hall.transform);
            for (float x = YardWest; x < YardEast; x += 4f)
            {
                wall.Box(new Vector3(x + 2f, 1.3f, YardEnd), new Vector3(3.94f, 2.6f, 0.25f));
                blocks.Box(new Vector3(x + 2f, 2.68f, YardEnd), new Vector3(3.98f, 0.16f, 0.42f));
            }

            hall.Solid(new Vector3((YardWest + YardEast) / 2f, 4f, YardEnd + 1f), new Vector3(YardEast - YardWest, 8f, 2f));
        }

        // What is kept in the yard, and a lamp at each side.
        void Kept()
        {
            var size = Steelwork.Long;
            var shape = ContainerMesh.Make(size);
            foreach (var (paint, x, level, z, turn) in new[] { (Style.Hex("2f4a5c"), 53.5f, 0, 53.4f, 1f), (Style.Orange, 54.1f, 1, 53.4f, -0.5f), (Style.Hex("5b6b4a"), 86.4f, 0, 53.2f, -2f), (Style.Cream, 47f, 0, 53.6f, 0f) })
                HallProps.Container(hall, shape, new Pose(new Vector3(x, level * size.y, z), Quaternion.Euler(0f, turn, 0f)), paint);
            foreach (float x in new[] { From - 4f, To + 4f })
            {
                blocks.Box(new Vector3(x, 0.4f, 47f), new Vector3(0.9f, 0.8f, 0.9f));
                steel.Box(new Vector3(x, 5.4f, 47f), new Vector3(0.2f, 10f, 0.2f)).Box(new Vector3(x, 10.4f, 46.2f), new Vector3(0.5f, 0.16f, 1.8f));
            }

            foreach (float x in new[] { 66f, 70.4f, 74.8f })
            {
                blocks.Box(new Vector3(x, 0.62f, 51f), new Vector3(2.7f, 0.56f, 0.45f)).Box(new Vector3(x, 0.17f, 51f), new Vector3(2.7f, 0.34f, 0.8f));
                orange.Box(new Vector3(x, 0.66f, 51f), new Vector3(1.3f, 0.2f, 0.47f));
            }
        }

        // The hall is drawn without shadows where they would only crawl. These boxes are seen by the sun alone.
        void Shade()
        {
            var made = new MeshMaker();
            const float end = Hall.Deep / 2f, high = Hall.High;
            foreach (var (at, size) in Roof()) made.Box(new Pose(new Vector3(at.x, high + 0.6f, at.y), Quaternion.identity), new Vector3(size.x, 0.3f, size.y));
            made.Box(new Pose(new Vector3((Hall.West + Hall.Far) / 2f, high / 2f, -end - 0.5f), Quaternion.identity), new Vector3(Hall.Far - Hall.West, high + 1f, 0.3f));
            made.Box(new Pose(new Vector3(Hall.West - 0.5f, high / 2f, 0f), Quaternion.identity), new Vector3(0.3f, high + 1f, Hall.Deep));
            made.Finish("Shade", Stores.Look("Roof"), hall.transform).shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        // Specks of dust that drift in the sun under the opening, and the air outside, heard near the gate.
        void Breeze()
        {
            var place = Made.Place(hall.transform, "Breeze", new Vector3((From + To) / 2f, 9f, 6f));
            Color none = new(1f, 0.93f, 0.8f, 0f), some = new(1f, 0.93f, 0.8f, 0.5f);
            var specks = Puffs.Make(place, "Specks", new Cloud { Count = 160, Burst = false, Life = 14f, Speed = (0.02f, 0.12f), Size = (0.02f, 0.05f), Spread = 180f, Tossed = 0.12f, Colours = new[] { none, some, some, none } });
            var room = specks.shape;
            (room.shapeType, room.scale) = (ParticleSystemShapeType.Box, new Vector3(24f, 16f, 26f));
            var all = specks.main;
            (all.prewarm, all.duration) = (true, 14f);
            specks.Play();
            var air = Sounds.Voice(Made.Place(hall.transform, "Outside", new Vector3((From + To) / 2f, 8f, Hall.Deep / 2f)).gameObject);
            (air.clip, air.loop, air.volume) = (Stores.Get<AudioClip>("wind_loop"), true, 0.1f);
            air.Play();
        }

        // A picture on a wide bow behind the yard: from 60 degrees left to 60 right, from 3 below the horizon to 23 over it.
        void Town()
        {
            const int parts = 24;
            const float middle = (From + To) / 2f, eye = 6f;
            var made = new MeshMaker();
            float low = eye + Off * Mathf.Tan(-3f * Mathf.Deg2Rad), top = eye + Off * Mathf.Tan(23f * Mathf.Deg2Rad);
            for (int i = 0; i <= parts; i++)
            {
                float share = i / (float)parts, turn = Mathf.Lerp(-60f, 60f, share) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                foreach (var (high, up) in new[] { (low, 0f), (top, 1f) }) made.Put(new Vector3(middle, high, 0f) + way * Off, -way, new Vector2(share, up));
                if (i > 0) made.Quad(i * 2 - 2, i * 2 - 1, i * 2 + 1, i * 2);
            }

            made.Finish("Town", Stores.Look("Town"), hall.transform, false);
        }
    }
}
