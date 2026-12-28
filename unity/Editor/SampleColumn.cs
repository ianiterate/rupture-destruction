using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// A fluted stone column on a square plinth under a square capital, with a <see cref="BreakableObject"/>
    /// cut by its Thickness (small pieces in the slender shaft, big ones in the plinth and capital): to try
    /// how an object breaks. Select it, drag <b>Break preview</b> to see its pieces, move the orange <b>breaks here</b> handle, and change the pattern,
    /// focus, unevenness and crack width; press Play and hit it with anything heavy.
    /// </summary>
    public static class SampleColumn
    {
        const int Segments = 80;   // around: a multiple of 8 for the square's corners and of 20 for the flutes
        const int Flutes = 20;

        enum Ring { Square, Round, Fluted }

        // The profile from the ground up: height, outline, and half-width (square) or radius (round), m.
        // Two rings at one height make a flat step.
        static readonly (float y, Ring kind, float size)[] Profile =
        {
            (0.00f, Ring.Square, 0.55f), (0.22f, Ring.Square, 0.55f),          // plinth
            (0.22f, Ring.Round, 0.50f), (0.27f, Ring.Round, 0.52f), (0.32f, Ring.Round, 0.50f),   // torus
            (0.32f, Ring.Round, 0.46f), (0.40f, Ring.Round, 0.46f),            // fillet
            (0.40f, Ring.Fluted, 0.42f), (1.50f, Ring.Fluted, 0.415f), (2.50f, Ring.Fluted, 0.395f),
            (3.45f, Ring.Fluted, 0.36f),                                        // shaft, tapering
            (3.45f, Ring.Round, 0.38f), (3.52f, Ring.Round, 0.40f), (3.60f, Ring.Round, 0.46f),
            (3.68f, Ring.Round, 0.52f),                                         // echinus
            (3.68f, Ring.Square, 0.58f), (3.85f, Ring.Square, 0.58f),          // abacus
        };

        /// <summary>Makes the sample column at a point of the open scene and returns its Breakable Object.</summary>
        /// <param name="position">Where its foot stands, world space.</param>
        /// <returns>The column's Breakable Object.</returns>
        public static BreakableObject Create(Vector3 position)
        {
            var go = new GameObject("Sample Column");
            go.transform.position = position;
            var mesh = Build();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SampleParts.Sample("Sample Stone");
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            // Switched off while it is set up: made in play, it would begin cutting itself with a new component's
            // settings, not the column's.
            go.SetActive(false);
            var breakable = go.AddComponent<BreakableObject>();
            breakable.material = BreakableBuildingBaker.Preset("Concrete");
            breakable.inside = BreakableBuildingBaker.BrokenInside;
            breakable.pieces = 150;
            breakable.ownStyle = true;
            breakable.style = new FractureStyle { pattern = FracturePattern.Thickness };
            breakable.focus = new Vector3(0f, 2.6f, -0.3f);
            breakable.focusSize = 0.35f;
            go.SetActive(true);
            return breakable;
        }

        [MenuItem("GameObject/Rupture/Sample Column", false, 11)]
        static void Menu(MenuCommand command) => RuptureCreateMenu.Place(Create(Vector3.zero).gameObject, command);

        // One closed surface turned round the column's axis, each band between two rings with its own
        // vertices so the steps keep sharp edges, and a cap at each end.
        static Mesh Build()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r + 1 < Profile.Length; r++)
            {
                int start = verts.Count;
                foreach (int k in new[] { r, r + 1 })
                    for (int j = 0; j <= Segments; j++)
                    {
                        float a = Angle(j);
                        float radius = Radius(Profile[k].kind, Profile[k].size, a);
                        verts.Add(new Vector3(Mathf.Cos(a) * radius, Profile[k].y, Mathf.Sin(a) * radius));
                        uvs.Add(new Vector2(a * 0.45f, Profile[k].y + radius * (k == r ? 0f : 0.001f)));
                    }
                for (int j = 0; j < Segments; j++)
                {
                    int lo = start + j, hi = start + Segments + 1 + j;
                    tris.AddRange(new[] { lo, hi, lo + 1, lo + 1, hi, hi + 1 });
                }
            }
            Cap(verts, uvs, tris, 0, false);
            Cap(verts, uvs, tris, Profile.Length - 1, true);
            return SampleParts.Solid("Sample Column", verts, uvs, tris);
        }

        static void Cap(List<Vector3> verts, List<Vector2> uvs, List<int> tris, int ring, bool top)
        {
            var (y, kind, size) = Profile[ring];
            int centre = verts.Count;
            verts.Add(new Vector3(0f, y, 0f)); uvs.Add(Vector2.zero);
            for (int j = 0; j <= Segments; j++)
            {
                float a = Angle(j), radius = Radius(kind, size, a);
                var p = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                verts.Add(p); uvs.Add(new Vector2(p.x, p.z));
            }
            // The same turn as the sides at the top, the other at the bottom, so both face out.
            for (int j = 0; j < Segments; j++)
                if (top) tris.AddRange(new[] { centre, centre + 2 + j, centre + 1 + j });
                else tris.AddRange(new[] { centre, centre + 1 + j, centre + 2 + j });
        }

        // The last point round is the first again, exactly, so the surface closes at the seam.
        static float Angle(int j) => (j % Segments) * Mathf.PI * 2f / Segments;

        static float Radius(Ring kind, float size, float angle)
        {
            switch (kind)
            {
                case Ring.Square: return size / Mathf.Max(Mathf.Abs(Mathf.Cos(angle)), Mathf.Abs(Mathf.Sin(angle)));
                case Ring.Fluted: return size - 0.035f * 0.5f * (1f + Mathf.Cos(angle * Flutes));
                default: return size;
            }
        }
    }
}
