using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What stands about in the hall: concrete blocks between the bays, racks of steel, pallets, a cabin, and the big doors.</summary>
    sealed class HallProps
    {
        readonly Hall hall;
        readonly HallMesh blocks, steel, orange, worn, cream;

        /// <summary>Initializes a new instance of the <see cref="HallProps"/> class.</summary>
        internal HallProps(Hall hall, HallMesh blocks, HallMesh steel, HallMesh orange, HallMesh worn, HallMesh cream)
            => (this.hall, this.blocks, this.steel, this.orange, this.worn, this.cream) = (hall, blocks, steel, orange, worn, cream);

        /// <summary>Puts all of it in its place.</summary>
        internal void Place()
        {
            for (int bay = 0; bay < Hall.Bays; bay++) Fence(bay);
            for (int bay = 0; bay < Hall.Bays; bay += 2)
                if (bay != Gate.Bay) Rack(Hall.Bay(bay).At(new Vector3(11.5f, 0f, 16.4f)));
            for (int bay = 1; bay < Hall.Bays; bay += 2) Pallets(Hall.Bay(bay).At(new Vector3(bay == Gate.Bay - 1 ? 7.3f : 11.5f, 0f, 16.2f)), bay);
            Store(Hall.Bay(Hall.Bays - 1));
            Door(Hall.West, -1f, true);
            Door(Hall.East, 1f, false);
            Cabin();
        }

        // A bay without a chapter is where the hall keeps what is to be broken next: containers, two high, and rows of blocks.
        void Store(Pose bay)
        {
            var size = Steelwork.Long;
            var shape = ContainerMesh.Make(size);
            foreach (var (paint, x, level, z, turn) in new[] { (Style.Orange, -4.6f, 0, 6.4f, 0f), (Style.Hex("2f4a5c"), 2.2f, 0, 6.5f, 0.6f), (Style.Cream, -4.4f, 1, 6.4f, 1.1f), (Style.Hex("5b6b4a"), -4.7f, 0, 3.4f, -0.9f), (Style.Hex("2f4a5c"), 5.4f, 0, -0.6f, 87f) })
            {
                Container(hall, shape, new Pose(bay.At(new Vector3(x, level * size.y, z)), bay.rotation * Quaternion.Euler(0f, -turn, 0f)), paint);
            }

            Pallets(bay.At(new Vector3(-3.4f, 0f, -0.8f)), 5);
            Pallets(bay.At(new Vector3(-3.2f, 0f, -3.4f)), 8);
        }

        /// <summary>Puts a container somewhere.</summary>
        /// <param name="hall">What it goes under.</param>
        /// <param name="shape">Its mesh.</param>
        /// <param name="at">The middle of its foot.</param>
        /// <param name="paint">Its colour.</param>
        internal static void Container(Hall hall, Mesh shape, Pose at, Color paint)
        {
            var box = Made.Of<BoxCollider>(hall.transform, "Container", at.position);
            box.transform.localRotation = at.rotation;
            (box.center, box.size) = (Vector3.up * (Steelwork.Long.y / 2f), Steelwork.Long);
            box.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
            var drawn = box.gameObject.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = Paints.Steel(paint, 0.55f);
            (drawn.renderingLayerMask, drawn.gameObject.layer) = (drawn.renderingLayerMask | HallMesh.Bounces, HallMesh.Mirrored);
        }

        // Blocks along a bay's right side, with a gap to walk through.
        void Fence(int bay)
        {
            var place = Hall.Bay(bay);
            for (int i = 0; i < 6; i++)
            {
                if (i == 4) continue;
                var at = place.At(new Vector3(11.5f, 0f, 9f - i * 3.1f));
                blocks.Box(at + Vector3.up * 0.62f, new Vector3(0.45f, 0.56f, 2.7f)).Box(at + Vector3.up * 0.17f, new Vector3(0.8f, 0.34f, 2.7f));
                orange.Box(at + Vector3.up * 0.66f, new Vector3(0.47f, 0.2f, 1.3f));
                hall.Solid(at + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 2.7f));
            }
        }

        /// <summary>Puts a rack along a wall, with beams and pipes on it.</summary>
        /// <param name="at">The middle of its foot.</param>
        internal void Rack(Vector3 at)
        {
            foreach (float x in new[] { -3f, 0f, 3f })
            {
                orange.Box(at + new Vector3(x, 1.6f, 0f), new Vector3(0.14f, 3.2f, 0.14f));
                for (int level = 0; level < 3; level++) steel.Box(at + new Vector3(x, 0.5f + level * 1.1f, 0f), new Vector3(0.1f, 0.12f, 1.7f));
            }

            for (int level = 0; level < 3; level++)
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.66f + level * 1.1f, z = 0.62f - i * 0.4f;
                    if ((level + i) % 3 != 0) worn.Beam(at + new Vector3(-3.8f + i * 0.1f, y + 0.05f, z), at + new Vector3(3.7f - level * 0.2f, y + 0.05f, z), 0.16f, 0.26f);
                    else steel.Box(at + new Vector3(0.1f, y - 0.02f, z), new Vector3(7.2f, 0.14f, 0.14f));
                }

            hall.Solid(at + Vector3.up * 1.6f, new Vector3(7.6f, 3.2f, 1.7f));
        }

        /// <summary>Puts blocks of concrete on pallets, stacked as they were left.</summary>
        /// <param name="at">The middle of their row.</param>
        /// <param name="seed">For how many, and how they lie.</param>
        internal void Pallets(Vector3 at, int seed)
        {
            var dice = new System.Random(seed);
            float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
            for (int i = 0; i < 4; i++)
            {
                var foot = at + new Vector3(-3.3f + i * 2.1f, 0f, Between(-0.3f, 0.3f));
                var turn = Quaternion.Euler(0f, Between(-4.5f, 4.5f), 0f);
                for (int board = 0; board < 5; board++) worn.Box(new Pose(foot + turn * new Vector3(0f, 0.13f, -0.5f + board * 0.25f), turn), new Vector3(1.4f, 0.03f, 0.18f));
                foreach (float x in new[] { -0.6f, 0f, 0.6f }) worn.Box(new Pose(foot + turn * new Vector3(x, 0.06f, 0f), turn), new Vector3(0.12f, 0.12f, 1.2f));
                int layers = dice.Next(1, 5);
                for (int layer = 0; layer < layers; layer++)
                    foreach (float x in new[] { -0.33f, 0.33f })
                        blocks.Box(new Pose(foot + turn * new Vector3(x, 0.36f + layer * 0.42f, 0f), turn * Quaternion.Euler(0f, Between(-1.7f, 1.7f), 0f)), new Vector3(0.62f, 0.4f, 1.1f));
                hall.Solid(foot + Vector3.up * 0.9f, new Vector3(1.5f, 1.8f, 1.3f));
            }
        }

        // A roller door in an end of the hall: shut, or rolled up.
        void Door(float end, float side, bool shut)
        {
            const float wide = Hall.DoorWide, high = Hall.DoorHigh;
            float x = end - side * 0.32f;
            if (shut) for (float y = 0.15f; y < high; y += 0.3f) worn.Box(new Vector3(x, y, 0f), new Vector3(0.1f, 0.26f, wide));
            else worn.Box(new Vector3(x, high - 0.2f, 0f), new Vector3(0.1f, 0.5f, wide));
            foreach (float z in new[] { -wide / 2f, wide / 2f })
            {
                orange.Box(new Vector3(x - side * 0.05f, high / 2f, z), new Vector3(0.4f, high, 0.4f));
                for (int i = 0; i < 6; i++) steel.Box(new Vector3(x - side * 0.055f, 0.4f + i * 0.7f, z), new Vector3(0.4f, 0.32f, 0.42f));
            }

            orange.Box(new Vector3(x - side * 0.15f, high + 0.4f, 0f), new Vector3(0.7f, 0.9f, wide + 1f));
            var turn = Quaternion.Euler(0f, side * 90f, 0f);
            if (shut) Words.Say(hall.transform, "KEEP CLEAR", new Pose(new Vector3(x - side * 0.08f, 4.6f, 0f), turn), 1.1f, Style.Ink);
            else Words.Say(hall.transform, Chapters.All[^1].Name.ToUpperInvariant(), new Pose(new Vector3(end - side * 0.32f, high + 2.3f, 0f), turn), 1.7f, Style.Ink);
        }

        // The control room, up on legs in a corner.
        void Cabin()
        {
            const float x = Hall.East - 4.4f, z = -33.4f, foot = 5.4f;
            foreach (var leg in new Vector3[] { new(-2.6f, 0f, -3.4f), new(2.6f, 0f, -3.4f), new(-2.6f, 0f, 3.4f), new(2.6f, 0f, 3.4f) })
                steel.Beam(new Vector3(x, 0f, z) + leg, new Vector3(x, foot, z) + leg, 0.3f, 0.3f);
            steel.Box(new Vector3(x, foot, z), new Vector3(6f, 0.3f, 7.6f));
            cream.Box(new Vector3(x, foot + 3.3f, z), new Vector3(6f, 0.2f, 7.6f)).Box(new Vector3(x, foot + 0.65f, z), new Vector3(5.8f, 1f, 7.4f)).Box(new Vector3(x + 1.4f, foot + 1.75f, z), new Vector3(3f, 3f, 7.4f));
            for (int i = 0; i <= 5; i++) steel.Box(new Vector3(x - 2.85f, foot + 2.15f, z - 3.6f + i * 1.44f), new Vector3(0.1f, 2.1f, 0.1f));
            orange.Box(new Vector3(x - 2.95f, foot + 0.65f, z), new Vector3(0.06f, 0.3f, 7.4f));
        }
    }
}
