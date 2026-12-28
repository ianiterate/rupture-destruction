using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The fire at a muzzle: ragged petals round a white core, and a tongue ahead, bright in the middle and gone at their tips.</summary>
    static class Star
    {
        const int Petals = 9;

        /// <summary>Makes it, about 1 m across, flying along +Z.</summary>
        internal static Mesh Make()
        {
            var (points, colours, corners) = (new List<Vector3>(), new List<Color>(), new List<int>());
            Color core = new(16f, 11f, 6f, 1f), tip = new(4f, 1.1f, 0.2f, 0f);
            void Petal(Vector3 way, Vector3 side, float length, float wide)
            {
                int first = points.Count;
                points.AddRange(new[] { Vector3.zero, way * (length * 0.3f) - side * wide, way * length, way * (length * 0.3f) + side * wide });
                colours.AddRange(new[] { core, tip, tip, tip });
                corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            for (int i = 0; i < Petals; i++)
            {
                float turn = (i + 0.35f * Mathf.Sin(i * 5f)) * 2f * Mathf.PI / Petals;
                Vector3 way = new(Mathf.Cos(turn), Mathf.Sin(turn), 0.3f), side = new(-Mathf.Sin(turn), Mathf.Cos(turn), 0f);
                Petal(way, side, 0.34f + 0.16f * Mathf.Sin(i * 7.3f + 1f), 0.1f);
            }

            // (The tongue is seen from the side.)
            foreach (var side in new[] { Vector3.right, Vector3.up }) Petal(Vector3.forward, side, 1.3f, 0.13f);
            var made = new Mesh { name = "Star", hideFlags = HideFlags.DontSave };
            made.SetVertices(points);
            made.SetColors(colours);
            made.SetUVs(0, points.ConvertAll(_ => new Vector2(0.5f, 0.5f)));
            made.SetTriangles(corners, 0);
            made.RecalculateBounds();
            return made;
        }
    }
}
