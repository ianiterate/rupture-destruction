using Godot;

namespace Rupture;

static class DustLook
{
    const int Side = 128;       // pixels; four different puffs, two by two
    static (ArrayMesh, UnityEngine.Material) puff, chip;

    /// <summary>A soft puff that faces the eye.</summary>
    internal static (ArrayMesh, UnityEngine.Material) Puff
    {
        get
        {
            if (puff.Item1 is not null) return puff;
            var square = new ArrayMesh();
            using var held = new UnityEngine.Still<Godot.Collections.Array>(new());
            var arrays = held.It;
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = new Godot.Vector3[] { new(-0.5f, -0.5f, 0f), new(0.5f, -0.5f, 0f), new(0.5f, 0.5f, 0f), new(-0.5f, 0.5f, 0f) };
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = new Godot.Vector2[] { new(0f, 1f), new(1f, 1f), new(1f, 0f), new(0f, 0f) };
            arrays[(int)Godot.Mesh.ArrayType.Index] = new[] { 0, 2, 1, 0, 3, 2 };
            square.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            var look = new ShaderMaterial { Shader = Looks.Shader("dust"), RenderPriority = 2 };
            look.SetShaderParameter("puffs", ImageTexture.CreateFromImage(Puffs()));
            return puff = (square, new UnityEngine.Material("Rupture dust", look));
        }
    }

    /// <summary>A small uneven wedge.</summary>
    internal static (ArrayMesh, UnityEngine.Material) Chip
    {
        get
        {
            if (chip.Item1 is not null) return chip;
            var corners = new Godot.Vector3[] { new(-0.5f, -0.3f, -0.4f), new(0.5f, -0.35f, -0.3f), new(0.1f, 0.4f, -0.5f), new(0f, -0.1f, 0.5f) };
            var faces = new[] { 0, 1, 2, 0, 3, 1, 1, 3, 2, 2, 3, 0 };
            var tool = new SurfaceTool();
            tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < faces.Length; i += 3)
            {
                Godot.Vector3 a = corners[faces[i]], b = corners[faces[i + 1]], c = corners[faces[i + 2]], n = (c - a).Cross(b - a).Normalized();
                // (Whichever way round it was written: outwards.)
                if (n.Dot(a + b + c) < 0f) { (b, c) = (c, b); n = -n; }
                foreach (var p in new[] { a, b, c }) { tool.SetNormal(n); tool.AddVertex(p); }
            }
            var look = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.95f };
            return chip = (tool.Commit(), new UnityEngine.Material("Rupture chips", look));
        }
    }

    internal static void Forget() { puff = default; chip = default; }

    // Round, soft at the edge, and uneven inside: four of them.
    static Image Puffs()
    {
        var image = Image.CreateEmpty(Side, Side, true, Image.Format.L8);
        using var noise = new FastNoiseLite { Seed = 7, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.045f, FractalOctaves = 3 };
        const int half = Side / 2;
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
            {
                float across = (x % half - half * 0.5f + 0.5f) / (half * 0.5f), up = (y % half - half * 0.5f + 0.5f) / (half * 0.5f);
                float from = System.MathF.Sqrt(across * across + up * up);
                float lump = noise.GetNoise2D(x + x / half * 500, y + y / half * 500) * 0.5f + 0.5f;
                float left = UnityEngine.Mathf.Clamp01(1f - from - (1f - lump) * 0.45f * UnityEngine.Mathf.Clamp01(from * 1.6f));
                float there = left * left * (3f - 2f * left) * UnityEngine.Mathf.Lerp(0.55f, 1f, lump);
                image.SetPixel(x, y, new Godot.Color(there, there, there));
            }
        image.GenerateMipmaps();
        return image;
    }
}
