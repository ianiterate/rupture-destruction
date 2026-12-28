using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>Plates and housings of one look with rounded edges, which catch the light as pressed and cast metal does. All of them become one mesh.</summary>
sealed class SoftMesh
{
    const int Steps = 4;        // of a rounded corner

    readonly Material look;
    readonly List<Vector3> points = new(), ways = new();
    readonly List<int> corners = new();

    /// <summary>Initializes a new instance of the <see cref="SoftMesh"/> class.</summary>
    /// <param name="look">What all of it looks like.</param>
    internal SoftMesh(Material look) => this.look = look;

    /// <summary>Adds a block with round edges.</summary>
    /// <param name="at">Its middle.</param>
    /// <param name="size">m.</param>
    /// <param name="edge">The radius of its edges, m.</param>
    internal SoftMesh Block(Vector3 at, Vector3 size, float edge = 0.03f) => Block(new Transform3D(Basis.Identity, at), size, edge);

    /// <summary>The same, turned.</summary>
    internal SoftMesh Block(Transform3D at, Vector3 size, float edge = 0.03f)
    {
        float z = size.Z / 2f, y = size.Y / 2f;
        return Housing(at, [new(-z, -y), new(-z, y), new(z, y), new(z, -y)], size.X, edge);
    }

    /// <summary>Adds a housing: an outline seen from the side, as wide as it is told.</summary>
    /// <param name="at">Where it is; its width lies along X.</param>
    /// <param name="outline">Z and Y of its corners, clockwise as seen with Z to the right, and nowhere hollow.</param>
    /// <param name="wide">m.</param>
    /// <param name="edge">The radius of its corners and edges, m.</param>
    internal SoftMesh Housing(Transform3D at, Vector2[] outline, float wide, float edge = 0.03f)
    {
        edge = Mathf.Min(edge, wide * 0.45f);
        var round = Rounded(outline, edge);
        int first = points.Count, n = round.Count;
        // (Four rings: the edge of the one face, its side, the side, and the edge of the other face.)
        foreach (var (side, inset) in new[] { (-1f, true), (-1f, false), (1f, false), (1f, true) })
            foreach (var (p, way) in round)
            {
                var q = inset ? p - way * edge : p;
                Put(at, new Vector3(side * (inset ? wide / 2f : wide / 2f - edge), q.Y, q.X), inset ? Vector3.Right * side : new Vector3(0f, way.Y, way.X));
            }

        for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < n; i++)
            {
                int a = first + ring * n + i, b = first + ring * n + (i + 1) % n;
                Corners(a, a + n, b + n, b);
            }

        for (int i = 1; i < n - 1; i++)
        {
            corners.AddRange([first, first + i, first + i + 1]);
            corners.AddRange([first + 3 * n, first + 3 * n + i + 1, first + 3 * n + i]);
        }

        return this;
    }

    /// <summary>Adds a sheet that is bent along a line, such as the blade of a dozer.</summary>
    /// <param name="line">Z and Y along it, from below.</param>
    /// <param name="wide">m.</param>
    /// <param name="thick">m, towards -Z.</param>
    internal SoftMesh Bent(Vector2[] line, float wide, float thick)
    {
        foreach (float side in new[] { 1f, -1f })
        {
            int first = points.Count;
            for (int i = 0; i < line.Length; i++)
            {
                var along = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).Normalized();
                var way = new Vector2(along.Y, -along.X) * side;
                var p = side > 0f ? line[i] : line[i] + way * thick;
                foreach (float x in new[] { -1f, 1f }) Put(Transform3D.Identity, new Vector3(x * wide / 2f, p.Y, p.X), new Vector3(0f, way.Y, way.X));
            }

            for (int i = 0; i < line.Length - 1; i++)
            {
                int a = first + i * 2;
                if (side > 0f) Corners(a, a + 2, a + 3, a + 1);
                else Corners(a + 1, a + 3, a + 2, a);
            }
        }

        return this;
    }

    void Put(Transform3D at, Vector3 point, Vector3 way)
    {
        points.Add(at * point);
        ways.Add((at.Basis * way).Normalized());
    }

    void Corners(int a, int b, int c, int d) => corners.AddRange([a, b, c, a, c, d]);

    // Each corner becomes a piece of a circle. Every point knows which way the outside is there.
    static List<(Vector2 at, Vector2 way)> Rounded(Vector2[] outline, float radius)
    {
        var made = new List<(Vector2, Vector2)>();
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 here = outline[i], before = (here - outline[(i + outline.Length - 1) % outline.Length]).Normalized(), after = (outline[(i + 1) % outline.Length] - here).Normalized();
            Vector2 a = new(-before.Y, before.X), b = new(-after.Y, after.X);
            var middle = here - (a + b) * (radius / (1f + a.Dot(b)));
            for (int step = 0; step <= Steps; step++)
            {
                var way = a.Slerp(b, step / (float)Steps).Normalized();
                made.Add((middle + way * radius, way));
            }
        }

        return made;
    }

    /// <summary>Puts it under a node.</summary>
    /// <param name="under">The node.</param>
    internal void Finish(Node under)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = ways.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, look);
        under.AddChild(new MeshInstance3D { Mesh = mesh, GIMode = GeometryInstance3D.GIModeEnum.Disabled });
    }
}
