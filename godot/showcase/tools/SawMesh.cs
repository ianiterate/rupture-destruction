using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>The disc of a circular saw, lying flat: a plate with slots, raked teeth of another metal, and a hub.</summary>
static class SawMesh
{
    const int Teeth = 36;

    /// <summary>Makes one.</summary>
    /// <param name="radius">m, to the tips of its teeth.</param>
    /// <param name="thick">m.</param>
    internal static ArrayMesh Make(float radius, float thick)
    {
        var mesh = new ArrayMesh();
        var outline = new List<Vector2>();
        float gullet = radius * 0.9f, step = Mathf.Tau / Teeth;
        for (int i = 0; i < Teeth; i++)
        {
            float at = i * step;
            outline.Add(Vector2.FromAngle(at) * gullet);
            outline.Add(Vector2.FromAngle(at + step * 0.08f) * radius);
            outline.Add(Vector2.FromAngle(at + step * 0.3f) * (radius * 0.985f));
            outline.Add(Vector2.FromAngle(at + step * 0.62f) * (gullet * 0.985f));
        }

        Plate(mesh, outline, thick / 2f, ToolLooks.Steel);
        Plate(mesh, Ring(radius * 0.32f), thick * 0.9f, ToolLooks.Paint);
        Plate(mesh, Ring(radius * 0.14f), thick * 2.6f, ToolLooks.Iron);
        for (int i = 0; i < 6; i++) Plate(mesh, Ring(radius * 0.025f, Vector2.FromAngle(i * Mathf.Tau / 6f) * radius * 0.23f), thick * 1.5f, ToolLooks.Iron);
        return mesh;
    }

    static List<Vector2> Ring(float radius, Vector2 round = default)
    {
        var ring = new List<Vector2>();
        for (int i = 0; i < 40; i++) ring.Add(round + Vector2.FromAngle(i * Mathf.Tau / 40f) * radius);
        return ring;
    }

    // Both faces and the rim of an outline that can be seen whole from its middle.
    static void Plate(ArrayMesh into, List<Vector2> outline, float half, Material look)
    {
        var made = new SurfaceTool();
        made.Begin(Mesh.PrimitiveType.Triangles);
        var middle = Vector2.Zero;
        foreach (var one in outline) middle += one / outline.Count;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            Face(made, Vector3.Up, At(middle, half), At(a, half), At(b, half));
            Face(made, Vector3.Down, At(middle, -half), At(b, -half), At(a, -half));
            var way = new Vector3((b - a).Y, 0f, -(b - a).X).Normalized();
            Face(made, way, At(a, half), At(a, -half), At(b, -half));
            Face(made, way, At(a, half), At(b, -half), At(b, half));
        }

        made.SetMaterial(look);
        made.Commit(into);
    }

    static Vector3 At(Vector2 flat, float high) => new(flat.X, high, flat.Y);

    static void Face(SurfaceTool made, Vector3 way, Vector3 a, Vector3 b, Vector3 c)
    {
        // (Godot's front is clockwise.)
        if ((b - a).Cross(c - a).Dot(way) > 0f) (b, c) = (c, b);
        foreach (var one in new[] { a, b, c })
        {
            made.SetNormal(way);
            made.AddVertex(one);
        }
    }
}
