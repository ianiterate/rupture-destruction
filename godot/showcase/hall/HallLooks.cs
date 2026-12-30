using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>What the hall is made of: scans of real concrete and metal (CC0, ambientcg.com), painted steel, and lamps.</summary>
sealed class HallLooks
{
    // (Godot lets go of a look that nothing holds, and would load it again as it is on disk.)
    static readonly System.Collections.Generic.List<Material> kept = [];

    internal Material Floor { get; } = Polished();

    internal Material Wall { get; } = Scan("Concrete002", 0.22f, new Color("a9a59d"), 1f);

    internal Material Block { get; } = Scan("Concrete034", 0.45f, new Color("c9c2b5"), 0.9f);

    internal Material Sheet { get; } = Metal(new Color("e9e0d0"), 0.72f);

    internal Material Steel { get; } = Metal(new Color("232529"), 0.55f);

    internal Material Orange { get; } = Metal(Look.Orange, 0.5f);

    internal Material Roof { get; } = Plain(new Color("2b2c30"), 0.9f);

    internal Material Worn { get; } = Scan("Metal063", 0.6f, new Color("8b8f96"), 0.8f, 0.85f);

    internal Material Lamp { get; } = Glow(new Color("fff1dc"), 4f);

    internal Material Gravel { get; } = Stones();

    internal Material Cream { get; } = Plain(new Color("e8e2d5"), 0.6f);

    /// <summary>The pale stone and concrete of Rupture's samples, a shade darker: under the lamps of the hall their grain would be lost.</summary>
    internal static void Shade()
    {
        foreach (var (name, colour, bumps) in new[] { ("stone", new Color("a79f91"), 1.3f), ("stone_inside", new Color("a39a8a"), 1.6f), ("concrete", new Color("98958d"), 1.1f) })
        {
            var look = (StandardMaterial3D)RuptureSamples.Look(name);
            (look.AlbedoColor, look.NormalScale) = (colour, bumps);
        }

        // (And brick a darker red: in daylight it was pink.)
        foreach (var (name, colour) in new[] { ("brick", new Color(0.5f, 0.47f, 0.47f)), ("brick_inside", new Color(0.62f, 0.4f, 0.335f)) })
        {
            var look = (StandardMaterial3D)Stock.Surface(name);
            look.AlbedoColor = colour;
            kept.Add(look);
        }

        // (Panes as smooth as in the sun would each mirror a lamp as a white glare.)
        foreach (string pane in new[] { "tower_glass", "glass" })
        {
            var look = (StandardMaterial3D)RuptureSamples.Look(pane);
            look.Roughness = 0.35f;
        }
    }

    /// <summary>
    /// Gives brick, boards and broken faces real depth: mortar lies behind the bricks, and hides behind them from aside. How deep, how open to the
    /// light and how rough each point is are one picture (tools/pack-mask.swift).
    /// </summary>
    internal static void Deepen()
    {
        foreach (var (name, of, metres) in new[] { ("brick", "brick", 0.012f), ("brick_inside", "broken", 0.012f), ("broken", "broken", 0.012f), ("stone_inside", "broken", 0.012f), ("timber", "planks", 0.006f) })
        {
            var look = (StandardMaterial3D)Stock.Surface(name);
            kept.Add(look);
            var packed = GD.Load<Texture2D>($"res://showcase/hall/textures/{of}_deep.png");
            (look.HeightmapEnabled, look.HeightmapTexture, look.HeightmapScale) = (true, packed, metres * look.Uv1Scale.X * 100f);
            (look.HeightmapDeepParallax, look.HeightmapMinLayers, look.HeightmapMaxLayers) = (true, 5, 14);
            (look.AOEnabled, look.AOTexture, look.AOTextureChannel) = (true, packed, BaseMaterial3D.TextureChannel.Green);
            (look.Roughness, look.RoughnessTexture, look.RoughnessTextureChannel) = (1f, packed, BaseMaterial3D.TextureChannel.Blue);
        }
    }

    /// <summary>The paint of windows and doors, and the panes in them: frame, door or pane.</summary>
    internal static Material Paint(string name) => GD.Load<Material>($"res://showcase/hall/looks/{name}.tres");

    internal static StandardMaterial3D Plain(Color colour, float rough, float metal = 0f) => new() { AlbedoColor = colour, Roughness = rough, Metallic = metal };

    /// <summary>Painted steel for something that moves: its bumps go along.</summary>
    /// <param name="paint">Its colour.</param>
    /// <param name="rough">0 a mirror, 1 dull.</param>
    internal static StandardMaterial3D Painted(Color paint, float rough)
    {
        var look = Metal(paint, rough);
        look.Uv1WorldTriplanar = false;
        return look;
    }

    /// <summary>Glass of a colour that one sees through.</summary>
    /// <param name="colour">Its colour.</param>
    internal static StandardMaterial3D Tinted(Color colour)
    {
        var look = Plain(new Color(colour, 0.55f), 0.06f);
        (look.Transparency, look.MetallicSpecular, look.CullMode) = (BaseMaterial3D.TransparencyEnum.Alpha, 0.8f, BaseMaterial3D.CullModeEnum.Disabled);
        return look;
    }

    /// <summary>A picture of what is outside: sky.jpg or town.png.</summary>
    internal static Texture2D Outside(string file) => GD.Load<Texture2D>($"res://showcase/hall/textures/{file}");

    /// <summary>The town outside: a picture as bright as it was taken, whatever the lamps do.</summary>
    internal static StandardMaterial3D Town() => new()
    {
        AlbedoTexture = Outside("town.png"),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        TextureRepeat = false,
        DisableFog = true,
        RenderPriority = -100,
    };

    static StandardMaterial3D Stones()
    {
        var look = Plain(new Color(0.55f, 0.53f, 0.49f), 1f);
        (look.AlbedoTexture, look.NormalEnabled, look.NormalTexture) = (Stock.Picture("gravel"), true, Stock.Picture("gravel_normal"));
        (look.Uv1Triplanar, look.Uv1WorldTriplanar, look.Uv1Scale) = (true, true, Vector3.One * 0.4f);
        return look;
    }

    static StandardMaterial3D Glow(Color colour, float strength)
    {
        var look = Plain(colour, 0.6f);
        (look.EmissionEnabled, look.Emission, look.EmissionEnergyMultiplier) = (true, colour, strength);
        return look;
    }

    static Texture2D Picture(string of, string kind) => GD.Load<Texture2D>($"res://showcase/hall/textures/{of}_{kind}.jpg");

    static StandardMaterial3D Scan(string of, float scale, Color tint, float rough, float metal = 0f)
    {
        var look = Bumped(of, scale, tint, rough, metal);
        look.AlbedoTexture = Picture(of, "Color");
        return look;
    }

    // Power-floated concrete: smooth, with a sheen that is worn off here and there.
    static StandardMaterial3D Polished()
    {
        var look = Scan("Concrete034", 0.14f, new Color("77746f"), 0.5f);
        look.NormalScale = 0.3f;
        return look;
    }

    // Paint on metal: its bumps and wear, not its colour.
    static StandardMaterial3D Metal(Color paint, float rough) => Bumped("Metal038", 0.25f, paint, rough, 0.05f);

    static StandardMaterial3D Bumped(string of, float scale, Color tint, float rough, float metal)
    {
        var look = Plain(tint, rough, metal);
        (look.NormalEnabled, look.NormalTexture, look.RoughnessTexture) = (true, Picture(of, "NormalGL"), Picture(of, "Roughness"));
        (look.Uv1Triplanar, look.Uv1WorldTriplanar, look.Uv1Scale) = (true, true, Vector3.One * scale);
        return look;
    }
}
