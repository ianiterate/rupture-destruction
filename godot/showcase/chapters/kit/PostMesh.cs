using Godot;

namespace Rupture.Showcase;

/// <summary>A steel post of I section, closed, with rings all the way up: without them there would be nothing to bend.</summary>
static class PostMesh
{
    const int Rings = 20;

    /// <summary>Makes one that stands on its end, with the middle of its foot at the origin.</summary>
    /// <param name="high">m.</param>
    /// <param name="wide">Its flanges, m.</param>
    /// <param name="paint">Its colour.</param>
    internal static ArrayMesh Make(float high, float wide, Material paint)
    {
        float flange = wide * 0.09f, web = wide * 0.06f, w = wide / 2f, f = w - flange, b = web / 2f;
        using var made = new SurfaceTool();
        made.Begin(Mesh.PrimitiveType.Triangles);
        Vector2[] line = [new(-w, -w), new(-w, -f), new(-b, -f), new(-b, f), new(-w, f), new(-w, w), new(w, w), new(w, f), new(b, f), new(b, -f), new(w, -f), new(w, -w)];
        for (int i = 0; i < line.Length; i++)
        {
            Vector2 from = line[i], to = line[(i + 1) % line.Length], side = (to - from).Normalized();
            var way = new Vector3(-side.Y, 0f, side.X);
            for (int ring = 0; ring < Rings; ring++)
            {
                float low = high * ring / Rings, top = high * (ring + 1) / Rings;
                Quad(made, way, new(from.X, low, from.Y), new(to.X, low, to.Y), new(to.X, top, to.Y), new(from.X, top, from.Y));
            }
        }

        foreach (float end in new[] { 0f, high })
            foreach (var (from, to) in new (Vector2, Vector2)[] { (new(-w, -w), new(w, -f)), (new(-b, -f), new(b, f)), (new(-w, f), new(w, w)) })
                Quad(made, end > 0f ? Vector3.Up : Vector3.Down, new(from.X, end, from.Y), new(to.X, end, from.Y), new(to.X, end, to.Y), new(from.X, end, to.Y));
        made.Index();
        made.GenerateTangents();
        made.SetMaterial(paint);
        return made.Commit();
    }

    // Four corners in a row, whichever way round: seen from the side it faces, Godot's front goes clockwise.
    static void Quad(SurfaceTool made, Vector3 way, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        bool turned = (b - a).Cross(c - a).Dot(way) > 0f;
        foreach (var at in turned ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d })
        {
            made.SetNormal(way);
            // (About a metre to a unit, for its bumps.)
            made.SetUV(way.Y != 0f ? new Vector2(at.X, at.Z) : new Vector2(at.X + at.Z, at.Y));
            made.AddVertex(at);
        }
    }
}
