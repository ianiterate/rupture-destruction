using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>Boxes and beams of a look, gathered into one mesh for each stretch of the hall, so a wall of a hundred ribs is drawn at once.</summary>
sealed class HallMesh
{
    const float Stretch = 24f;      // m along the hall

    readonly Material look;
    readonly Dictionary<int, (List<Vector3> points, List<Vector3> ways, List<int> corners)> parts = new();

    /// <summary>Initializes a new instance of the <see cref="HallMesh"/> class.</summary>
    /// <param name="look">What all of it looks like. Its pictures are laid on in metres of the hall.</param>
    internal HallMesh(Material look) => this.look = look;

    /// <summary>Adds a box.</summary>
    /// <param name="at">Its middle.</param>
    /// <param name="size">Its size.</param>
    internal HallMesh Box(Vector3 at, Vector3 size) => Box(new Transform3D(Basis.Identity, at), size);

    /// <summary>Adds a box that is turned. One longer than a stretch is divided.</summary>
    internal HallMesh Box(Transform3D at, Vector3 size)
    {
        if (size.X > Stretch && at.Basis.IsEqualApprox(Basis.Identity))
        {
            int count = Mathf.CeilToInt(size.X / Stretch);
            float wide = size.X / count;
            for (int i = 0; i < count; i++) Add(at.Translated(Vector3.Right * ((i + 0.5f) * wide - size.X / 2f)), size with { X = wide });
            return this;
        }

        Add(at, size);
        return this;
    }

    void Add(Transform3D at, Vector3 size)
    {
        int stretch = Mathf.FloorToInt(at.Origin.X / Stretch);
        if (!parts.TryGetValue(stretch, out var part)) parts[stretch] = part = (new(), new(), new());
        var half = size / 2f;
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 way = Vector3.Zero, across = Vector3.Zero, up = Vector3.Zero;
                way[axis] = side;
                across[(axis + 1) % 3] = 1f;
                up[(axis + 2) % 3] = side;
                int first = part.points.Count;
                foreach (var (a, b) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                {
                    part.points.Add(at * ((way + across * a + up * b) * half));
                    part.ways.Add((at.Basis * way).Normalized());
                }

                foreach (int corner in new[] { 0, 1, 2, 0, 2, 3 }) part.corners.Add(first + corner);
            }
    }

    /// <summary>Adds a rolled beam: two flanges and a web.</summary>
    /// <param name="from">One end.</param>
    /// <param name="to">The other.</param>
    /// <param name="wide">How wide its flanges are.</param>
    /// <param name="high">How far apart they are.</param>
    internal HallMesh Beam(Vector3 from, Vector3 to, float wide, float high)
    {
        var along = to - from;
        float length = along.Length(), thick = Math.Min(0.04f, high * 0.12f);
        var turn = Basis.LookingAt(along / length, Mathf.Abs(along.Y) < 0.9f * length ? Vector3.Up : Vector3.Right);
        foreach (float side in new[] { -1f, 1f }) Add(new Transform3D(turn, (from + to) / 2f + turn * new Vector3(0f, side * (high - thick) / 2f, 0f)), new Vector3(wide, thick, length));
        Add(new Transform3D(turn, (from + to) / 2f), new Vector3(thick * 0.8f, high - 2f * thick, length));
        return this;
    }

    /// <summary>Puts it under a node.</summary>
    /// <param name="under">The node.</param>
    /// <param name="shadows">Whether it casts shadows.</param>
    internal void Finish(Node under, bool shadows = true)
    {
        foreach (var (points, ways, corners) in parts.Values)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = ways.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = corners.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, look);
            under.AddChild(new MeshInstance3D
            {
                Mesh = mesh,
                GIMode = GeometryInstance3D.GIModeEnum.Static,
                CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
