using System;
using System.Collections.Generic;
using Godot;
using Rupture.Baked;
using Rupture.Editor;

namespace Rupture;

/// <summary>The loads of a building as colours over it, in play and before it.</summary>
sealed class LoadsView : IDisposable
{
    readonly MeshInstance3D shown;

    /// <summary>Initializes a new instance of the <see cref="LoadsView"/> class. Nothing is shown yet.</summary>
    /// <param name="building">The building they are drawn over.</param>
    internal LoadsView(RuptureBuilding building)
    {
        shown = new MeshInstance3D
        {
            Name = "Loads",
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                VertexColorUseAsAlbedo = true,
                VertexColorIsSrgb = true,
                DisableFog = true,
            },
        };
        // (Of no owner, so it is never saved with the scene.)
        building.AddChild(shown, false, Node.InternalMode.Back);
    }

    /// <summary>What a building in play carries now.</summary>
    internal void Show(BakedBuilding live) => Put(LoadsMesh.Of(live));

    /// <summary>What it would carry.</summary>
    internal void Show(LoadTrial trial) => Put(LoadsMesh.Of(trial));

    /// <summary>What a heat leaves of its strength.</summary>
    /// <param name="building">The building.</param>
    /// <param name="left">For each element in the heat, the share it has left.</param>
    internal void Show(BakedBuilding building, Dictionary<int, float> left) => Put(LoadsMesh.Of(building, left));

    /// <summary>What fields would do to it.</summary>
    internal void Show(FieldTrial trial) => Put(LoadsMesh.Of(trial));

    void Put(ArrayMesh mesh)
    {
        if (!GodotObject.IsInstanceValid(shown)) return;
        var was = shown.Mesh;
        shown.Mesh = mesh;
        was?.Dispose();
    }

    /// <summary>The building is seen again as it is.</summary>
    public void Dispose()
    {
        if (!GodotObject.IsInstanceValid(shown)) return;
        Put(null);
        shown.QueueFree();
    }
}
