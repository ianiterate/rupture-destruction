using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The disc of a circular saw, lying flat: a plate with slots, raked teeth of another metal, and a hub.</summary>
    static class SawMesh
    {
        const int Teeth = 36;

        /// <summary>Makes one.</summary>
        /// <param name="radius">m, to the tips of its teeth.</param>
        /// <param name="thick">m.</param>
        internal static Shape Make(float radius, float thick)
        {
            var made = new Shape();
            var outline = new List<Vector2>();
            float gullet = radius * 0.9f, step = Mathf.PI * 2f / Teeth;
            for (int i = 0; i < Teeth; i++)
            {
                float at = i * step;
                outline.Add(Round(at) * gullet);
                outline.Add(Round(at + step * 0.08f) * radius);
                outline.Add(Round(at + step * 0.3f) * (radius * 0.985f));
                outline.Add(Round(at + step * 0.62f) * (gullet * 0.985f));
            }

            Material iron = Stores.Look("Iron");
            Plate(made.Of(Stores.Look("Bright")), outline, thick / 2f);
            Plate(made.Of(Stores.Look("Orange")), Ring(radius * 0.32f), thick * 0.9f);
            Plate(made.Of(iron), Ring(radius * 0.14f), thick * 2.6f);
            for (int i = 0; i < 6; i++) Plate(made.Of(iron), Ring(radius * 0.025f, Round(i * Mathf.PI / 3f) * (radius * 0.23f)), thick * 1.5f);
            return made;
        }

        static Vector2 Round(float at) => new(Mathf.Cos(at), Mathf.Sin(at));

        static List<Vector2> Ring(float radius, Vector2 middle = default)
        {
            var ring = new List<Vector2>();
            for (int i = 0; i < 40; i++) ring.Add(middle + Round(i * Mathf.PI / 20f) * radius);
            return ring;
        }

        // Both faces and the rim of an outline that can be seen whole from its middle.
        static void Plate(MeshMaker made, List<Vector2> outline, float half)
        {
            var middle = Vector2.zero;
            foreach (var one in outline) middle += one / outline.Count;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                Face(made, Vector3.up, At(middle, half), At(a, half), At(b, half));
                Face(made, Vector3.down, At(middle, -half), At(b, -half), At(a, -half));
                var way = -At(Vector2.Perpendicular(b - a), 0f).normalized;
                Face(made, way, At(a, half), At(a, -half), At(b, -half));
                Face(made, way, At(a, half), At(b, -half), At(b, half));
            }
        }

        static Vector3 At(Vector2 flat, float high) => new(flat.x, high, flat.y);

        static void Face(MeshMaker made, Vector3 way, Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), way) < 0f) (b, c) = (c, b);
            made.Tri(made.Put(a, way), made.Put(b, way), made.Put(c, way));
        }
    }
}
