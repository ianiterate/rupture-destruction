#if TOOLS
using System;
using Godot;
using Rupture.Baked;

namespace Rupture.EditorSide;

/// <summary>The pieces of a baked building pulled apart, in place of the building while it is looked at.</summary>
sealed class PiecesPreview : IDisposable
{
    readonly BakedStructure baked;
    readonly MeshInstance3D shown;
    readonly HiddenParts hidden;

    internal PiecesPreview(RuptureBuilding building, BakedStructure baked)
    {
        this.baked = baked;
        hidden = new HiddenParts(building);
        shown = new MeshInstance3D { MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f } };
        // (Of no owner, so it is never saved with the scene.)
        building.AddChild(shown, false, Node.InternalMode.Back);
    }

    /// <summary>The building is seen again as it is.</summary>
    public void Dispose()
    {
        hidden.Dispose();
        if (GodotObject.IsInstanceValid(shown)) shown.QueueFree();
    }

    /// <summary>Shows them so far apart, 0 to 1.</summary>
    internal void Pull(float share)
    {
        if (GodotObject.IsInstanceValid(shown)) shown.Mesh = ApartMesh.Of(baked, share);
    }
}
#endif
