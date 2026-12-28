using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Plates and housings of one look with rounded edges, which catch the light as pressed and cast metal does. All of them become one mesh.</summary>
    sealed class SoftMesh
    {
        const int Steps = 4;        // of a rounded corner

        static readonly (float side, bool inset)[] rings = { (-1f, true), (-1f, false), (1f, false), (1f, true) };

        readonly Material look;
        readonly MeshMaker made = new();

        /// <summary>Initializes a new instance of the <see cref="SoftMesh"/> class.</summary>
        /// <param name="look">What all of it looks like.</param>
        internal SoftMesh(Material look) => this.look = look;

        /// <summary>Adds a block with round edges.</summary>
        /// <param name="at">Its middle.</param>
        /// <param name="size">m.</param>
        /// <param name="edge">The radius of its edges, m.</param>
        internal SoftMesh Block(Vector3 at, Vector3 size, float edge = 0.03f) => Block(new Pose(at, Quaternion.identity), size, edge);

        /// <summary>The same, turned.</summary>
        internal SoftMesh Block(Pose at, Vector3 size, float edge = 0.03f)
        {
            float z = size.z / 2f, y = size.y / 2f;
            return Housing(at, new Vector2[] { new(-z, -y), new(-z, y), new(z, y), new(z, -y) }, size.x, edge);
        }

        /// <summary>Adds a housing: an outline seen from the side, as wide as it is told.</summary>
        /// <param name="at">Where it is; its width lies along X.</param>
        /// <param name="outline">Z and Y of its corners, clockwise as seen with Z to the right, and nowhere hollow.</param>
        /// <param name="wide">m.</param>
        /// <param name="edge">The radius of its corners and edges, m.</param>
        internal SoftMesh Housing(Pose at, Vector2[] outline, float wide, float edge = 0.03f)
        {
            edge = Mathf.Min(edge, wide * 0.45f);
            var round = Rounded(outline, edge);
            int first = made.Count, n = round.Count;
            // (Four rings: the edge of the one face, its side, the side, and the edge of the other face.)
            foreach (var (side, inset) in rings)
                foreach (var (p, way) in round)
                {
                    var q = inset ? p - way * edge : p;
                    Put(at, new Vector3(side * (inset ? wide / 2f : wide / 2f - edge), q.y, q.x), inset ? Vector3.right * side : new Vector3(0f, way.y, way.x));
                }

            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < n; i++)
                {
                    int a = first + ring * n + i, b = first + ring * n + (i + 1) % n;
                    made.Quad(a, b, b + n, a + n);
                }

            for (int i = 1; i < n - 1; i++)
            {
                made.Tri(first, first + i + 1, first + i);
                made.Tri(first + 3 * n, first + 3 * n + i, first + 3 * n + i + 1);
            }

            return this;
        }

        /// <summary>Adds a sheet that is bent along a line, such as the blade of a dozer.</summary>
        /// <param name="line">Z and Y along it, from below.</param>
        /// <param name="wide">m.</param>
        /// <param name="thick">m, towards -Z.</param>
        internal SoftMesh Bent(Vector2[] line, float wide, float thick)
        {
            for (int side = 1; side >= -1; side -= 2)
            {
                int first = made.Count;
                for (int i = 0; i < line.Length; i++)
                {
                    var along = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                    var way = Vector2.Perpendicular(along) * -side;
                    var p = side > 0 ? line[i] : line[i] + way * thick;
                    for (int x = -1; x <= 1; x += 2) Put(Pose.identity, new Vector3(x * wide / 2f, p.y, p.x), new Vector3(0f, way.y, way.x));
                }

                for (int i = 0; i < line.Length - 1; i++)
                {
                    int a = first + i * 2;
                    if (side > 0) made.Quad(a, a + 1, a + 3, a + 2);
                    else made.Quad(a + 1, a, a + 2, a + 3);
                }
            }

            return this;
        }

        void Put(Pose at, Vector3 point, Vector3 way) => made.Put(at.position + at.rotation * point, at.rotation * way);

        // Each corner becomes a piece of a circle. Every point knows which way the outside is there.
        static List<(Vector2 at, Vector2 way)> Rounded(Vector2[] outline, float radius)
        {
            var all = new List<(Vector2, Vector2)>();
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 here = outline[i], before = (here - outline[(i + outline.Length - 1) % outline.Length]).normalized, after = (outline[(i + 1) % outline.Length] - here).normalized;
                Vector2 a = Vector2.Perpendicular(before), b = Vector2.Perpendicular(after);
                var middle = here - (a + b) * (radius / (1f + Vector2.Dot(a, b)));
                for (int step = 0; step <= Steps; step++)
                {
                    Vector2 way = Vector3.Slerp(a, b, step / (float)Steps).normalized;
                    all.Add((middle + way * radius, way));
                }
            }

            return all;
        }

        /// <summary>Puts it under something.</summary>
        /// <param name="under">That.</param>
        internal MeshRenderer Finish(Transform under) => made.Finish(look.name, look, under);
    }
}
