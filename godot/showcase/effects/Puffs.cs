using Godot;

namespace Rupture.Showcase;

/// <summary>Particles of light and smoke: what the effects of the tools are put together from.</summary>
static class Puffs
{
    static GradientTexture2D soft;

    // A round spot that fades to its edge.
    static GradientTexture2D Soft => soft ??= new GradientTexture2D
    {
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient { Offsets = [0f, 0.55f, 1f], Colors = [Colors.White, new Color(1f, 1f, 1f, 0.45f), new Color(1f, 1f, 1f, 0f)] },
    };

    /// <summary>A quad that always faces the camera, with that spot on it.</summary>
    /// <param name="size">How large, m.</param>
    /// <param name="shines">It adds light; else it covers.</param>
    internal static QuadMesh Quad(float size, bool shines) => new()
    {
        Size = Vector2.One * size,
        Material = new StandardMaterial3D
        {
            ShadingMode = shines ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerVertex,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = shines ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            BillboardKeepScale = true,
            VertexColorUseAsAlbedo = true,
            AlbedoTexture = Soft,
            ProximityFadeEnabled = true,
            ProximityFadeDistance = 0.4f,
        },
    };

    /// <summary>How something changes colour over its life.</summary>
    /// <param name="colours">Its colours, evenly spread over it.</param>
    internal static GradientTexture1D Over(params Color[] colours)
    {
        var offsets = new float[colours.Length];
        for (int i = 0; i < offsets.Length; i++) offsets[i] = i / (offsets.Length - 1f);
        return new GradientTexture1D { UseHdr = true, Gradient = new Gradient { Offsets = offsets, Colors = colours } };
    }

    /// <summary>How something grows over its life.</summary>
    /// <param name="from">Its share of its size at first.</param>
    /// <param name="to">And in the end.</param>
    internal static CurveTexture Grows(float from, float to)
    {
        var curve = new Curve { MaxValue = Mathf.Max(1f, Mathf.Max(from, to)) };
        curve.AddPoint(new Vector2(0f, from), 0f, 3f * (to - from));
        curve.AddPoint(new Vector2(1f, to));
        return new CurveTexture { Curve = curve };
    }
}
