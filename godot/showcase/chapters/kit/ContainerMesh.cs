using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>A steel shipping container: walls and roof of folded sheet between posts and rails, and doors with their bars. It is closed.</summary>
sealed class ContainerMesh : System.IDisposable
{
    const float Post = 0.15f, Rail = 0.13f, Fold = 0.28f, Deep = 0.036f;     // m

    readonly SurfaceTool made = new();
    readonly Vector3 half;

    ContainerMesh(Vector3 size) => half = size / 2f;

    /// <inheritdoc />
    public void Dispose() => made.Dispose();

    /// <summary>Makes one, with the middle of its foot at the origin. Its doors are at +X.</summary>
    /// <param name="size">m.</param>
    /// <param name="look">Its paint.</param>
    internal static ArrayMesh Make(Vector3 size, Material look)
    {
        using var one = new ContainerMesh(size);
        one.made.Begin(Mesh.PrimitiveType.Triangles);
        one.Frame();
        one.Walls();
        one.Doors();
        one.made.SetMaterial(look);
        return one.made.Commit();
    }

    void Frame()
    {
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f }) Box(new Vector3(x * (half.X - Post / 2f), half.Y, z * (half.Z - Post / 2f)), new Vector3(Post, half.Y * 2f, Post));
        foreach (float y in new[] { Rail / 2f, half.Y * 2f - Rail / 2f })
        {
            foreach (float z in new[] { -1f, 1f }) Box(new Vector3(0f, y, z * (half.Z - Rail / 2f)), new Vector3(2f * (half.X - Post), Rail, Rail));
            foreach (float x in new[] { -1f, 1f }) Box(new Vector3(x * (half.X - Rail / 2f), y, 0f), new Vector3(Rail, Rail, 2f * (half.Z - Post)));
        }
    }

    // Sheets between the frame, their folds upright; across on the roof.
    void Walls()
    {
        float low = Rail, high = half.Y * 2f - Rail, longs = half.X - Post, across = half.Z - Post;
        Sheet(new Vector3(-longs, low, half.Z - 0.03f), Vector3.Right, Vector3.Up, 2f * longs, high - low);
        Sheet(new Vector3(longs, low, -half.Z + 0.03f), Vector3.Left, Vector3.Up, 2f * longs, high - low);
        Sheet(new Vector3(-half.X + 0.03f, low, -across), Vector3.Back, Vector3.Up, 2f * across, high - low);
        Sheet(new Vector3(-longs, half.Y * 2f - 0.02f, across), Vector3.Right, Vector3.Forward, 2f * longs, 2f * across);
        Quad(new Vector3(-longs, 0.02f, -across), new Vector3(longs, 0.02f, -across), new Vector3(longs, 0.02f, across), new Vector3(-longs, 0.02f, across));
    }

    // Two flat doors with four bars, each with its handle.
    void Doors()
    {
        float face = half.X - 0.05f, across = half.Z - Post, low = Rail, high = half.Y * 2f - Rail;
        foreach (float side in new[] { -1f, 1f })
        {
            Box(new Vector3(face, (low + high) / 2f, side * across / 2f), new Vector3(0.05f, high - low, across - 0.012f));
            foreach (float at in new[] { 0.26f, 0.72f })
            {
                Box(new Vector3(half.X - 0.005f, half.Y, side * across * at), new Vector3(0.035f, high - low + 0.1f, 0.035f));
                Box(new Vector3(half.X + 0.015f, half.Y * 0.95f, side * (across * at + 0.12f)), new Vector3(0.022f, 0.035f, 0.3f));
                foreach (float y in new[] { low + 0.12f, high - 0.12f }) Box(new Vector3(half.X - 0.01f, y, side * across * at), new Vector3(0.06f, 0.07f, 0.11f));
            }
        }
    }

    // Folded sheet: flat, in, flat, out.
    void Sheet(Vector3 from, Vector3 along, Vector3 up, float wide, float high)
    {
        var inward = up.Cross(along);
        int folds = Mathf.RoundToInt(wide / Fold);
        float fold = wide / folds;
        var line = new List<Vector3>();
        for (int i = 0; i < folds; i++)
            foreach (var (share, depth) in new[] { (0f, 0f), (0.3f, 0f), (0.45f, Deep), (0.85f, Deep) }) line.Add(from + along * ((i + share) * fold) + inward * depth);
        line.Add(from + along * wide);
        for (int i = 0; i + 1 < line.Count; i++) Quad(line[i], line[i + 1], line[i + 1] + up * high, line[i] + up * high);
    }

    void Box(Vector3 at, Vector3 size)
    {
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 way = Vector3.Zero, across = Vector3.Zero, up = Vector3.Zero;
                way[axis] = side * size[axis] / 2f;
                across[(axis + 1) % 3] = side * size[(axis + 1) % 3] / 2f;
                up[(axis + 2) % 3] = size[(axis + 2) % 3] / 2f;
                Quad(at + way - across - up, at + way + across - up, at + way + across + up, at + way - across + up);
            }
    }

    // Seen from outside its corners go round against the clock; Godot's front is clockwise.
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        made.SetNormal((b - a).Cross(d - a).Normalized());
        foreach (var one in new[] { a, c, b, a, d, c }) made.AddVertex(one);
    }
}
