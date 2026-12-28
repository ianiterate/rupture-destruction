using Godot;

namespace Rupture;

/// <summary>What is drawn where nobody gave a material.</summary>
static class UsualLooks
{
    static StandardMaterial3D plain, broken;

    /// <summary>For a surface that has none of its own.</summary>
    internal static StandardMaterial3D Plain => plain ??= new StandardMaterial3D { ResourceName = "Plain", AlbedoColor = new Color(0.8f, 0.8f, 0.8f), Roughness = 0.8f };

    /// <summary>For the faces that breaking opens: rough, and darker than a finished wall.</summary>
    internal static StandardMaterial3D Broken => broken ??= new StandardMaterial3D { ResourceName = PieceLooks.BrokenInside, AlbedoColor = new Color(0.46f, 0.44f, 0.41f), Roughness = 1f };
}
