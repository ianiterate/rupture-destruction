using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A wheel of the dozer: a tyre with a coarse tread, and its rim with a ring of bolts.</summary>
    static class TruckWheel
    {
        const float Wide = 0.52f;       // m
        const int Lugs = 22, Bolts = 10;

        /// <summary>Makes one, rolling round its X axis.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="radius">m.</param>
        /// <param name="left">Whether its outside is at -X.</param>
        internal static Transform Put(Transform under, float radius, bool left)
        {
            var rubber = Paints.Plain(Style.Hex("151618"), 0.9f);
            float tread = radius * 0.93f, bead = radius * 0.54f;
            var shape = new Shape().Turn(rubber, new Vector3[]
            {
                new(-Wide * 0.44f, bead), new(-Wide * 0.5f, bead * 1.12f), new(-Wide * 0.52f, radius * 0.76f), new(-Wide * 0.47f, radius * 0.88f), new(-Wide * 0.38f, tread), new(0f, tread * 1.01f),
                new(Wide * 0.38f, tread), new(Wide * 0.47f, radius * 0.88f), new(Wide * 0.52f, radius * 0.76f), new(Wide * 0.5f, bead * 1.12f), new(Wide * 0.44f, bead),
            }, 56).Turn(Paints.Steel(Style.Orange, 0.45f), new Vector3[]
            {
                new(-Wide * 0.4f, 0f), new(-Wide * 0.4f, bead), new(Wide * 0.46f, bead), new(Wide * 0.49f, bead * 0.97f), new(Wide * 0.49f, bead * 0.9f), new(Wide * 0.4f, bead * 0.86f),
                new(Wide * 0.14f, bead * 0.74f), new(Wide * 0.14f, bead * 0.46f), new(Wide * 0.3f, bead * 0.4f), new(Wide * 0.32f, bead * 0.36f), new(Wide * 0.32f, 0f),
            }, 48);
            for (int i = 0; i < Lugs * 2; i++)
            {
                float side = i % 2 * 2 - 1;
                var turn = Quaternion.Euler(0f, i * 180f / Lugs, 0f);
                // (Slanted, those of the one side between those of the other.)
                shape.Box(rubber, new Pose(turn * new Vector3(0f, side * Wide * 0.24f, radius * 0.955f), turn * Quaternion.Euler(0f, 0f, side * 31.5f)), new Vector3(0.062f, Wide * 0.56f, radius * 0.1f));
            }

            for (int i = 0; i < Bolts; i++)
            {
                var turn = Quaternion.Euler(0f, i * 360f / Bolts, 0f);
                shape.Box(Stores.Look("Bright"), new Pose(turn * new Vector3(0f, Wide * 0.155f, bead * 0.6f), turn), new Vector3(0.036f, 0.035f, 0.036f));
            }

            // (Turned shapes stand upright, so it is laid on its side.)
            var made = Made.Place(under, "WheelLook");
            shape.Under(made, "Tyre").transform.localRotation = Quaternion.Euler(0f, 0f, left ? 90f : -90f);
            return made;
        }
    }
}
