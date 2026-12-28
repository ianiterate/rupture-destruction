using Godot;

namespace Rupture.Showcase;

/// <summary>What the tools are made of.</summary>
static class ToolLooks
{
    /// <summary>Forged iron: dark, worn, a little shine.</summary>
    internal static StandardMaterial3D Iron { get; } = Metal(new Color("2a2b30"), 0.55f, 0.85f);

    /// <summary>Bright steel.</summary>
    internal static StandardMaterial3D Steel { get; } = Metal(new Color("b9bcc2"), 0.35f, 0.95f);

    /// <summary>Blued steel, for a gun that is seen from near by.</summary>
    internal static StandardMaterial3D Gun { get; } = Near(new Color("2a2c30"), 0.5f, 0.45f);

    /// <summary>What a hand is on.</summary>
    internal static StandardMaterial3D Rubber { get; } = Near(new Color("141518"), 0.72f, 0f);

    /// <summary>The glass of a sight.</summary>
    internal static StandardMaterial3D Lens { get; } = new() { AlbedoColor = new Color(0.25f, 0.42f, 0.45f, 0.35f), Roughness = 0.08f, MetallicSpecular = 0.8f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };

    /// <summary>Orange paint on metal.</summary>
    internal static StandardMaterial3D Paint { get; } = Metal(Look.Orange, 0.5f, 0.1f);

    /// <summary>Copper, for a bullet.</summary>
    internal static StandardMaterial3D Copper { get; } = Metal(new Color("c98a5a"), 0.3f, 0.95f);

    /// <summary>What is not there yet: where a shape would go.</summary>
    internal static StandardMaterial3D Ghost { get; } = new()
    {
        AlbedoColor = new Color(Look.Orange, 0.28f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Back,
        RimEnabled = true,
    };

    static StandardMaterial3D Metal(Color colour, float rough, float metal)
    {
        var look = new StandardMaterial3D { AlbedoColor = colour, Roughness = rough, Metallic = metal };
        (look.NormalEnabled, look.NormalScale, look.NormalTexture) = (true, 0.6f, Sheet("NormalGL"));
        look.RoughnessTexture = Sheet("Roughness");
        (look.Uv1Triplanar, look.Uv1Scale) = (true, Vector3.One * 0.8f);
        return look;
    }

    // (Its grain is fine enough for something that is held before the eyes.)
    static StandardMaterial3D Near(Color colour, float rough, float metal)
    {
        var look = Metal(colour, rough, metal);
        (look.NormalScale, look.Uv1Scale) = (0.35f, Vector3.One * 5f);
        return look;
    }

    static Texture2D Sheet(string kind) => GD.Load<Texture2D>($"res://showcase/hall/textures/Metal038_{kind}.jpg");

    /// <summary>Something that glows by itself.</summary>
    /// <param name="colour">Its colour.</param>
    /// <param name="strength">How brightly.</param>
    internal static StandardMaterial3D Glow(Color colour, float strength) => new()
    {
        AlbedoColor = colour,
        EmissionEnabled = true,
        Emission = colour,
        EmissionEnergyMultiplier = strength,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
    };
}
