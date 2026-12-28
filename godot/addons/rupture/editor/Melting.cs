#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>One object as it is drawn while it melts in the preview, in place of its own mesh.</summary>
sealed class Melting : IDisposable
{
    readonly MeltableObject one;
    readonly HeatTrial trial;
    readonly HiddenParts hidden;
    readonly GlowLight shine = new();

    Melting(MeltableObject one, HeatTrial trial, MeshInstance3D mesh)
    {
        this.one = one;
        this.trial = trial;
        hidden = new HiddenParts(mesh);
    }

    /// <summary>The share of it that has melted.</summary>
    internal float Melted => trial.Hot.Melted;

    /// <summary>The lowest point of what is still solid, in the world.</summary>
    internal float Lowest => Geometry.Across(trial.Hot.Mesh.bounds, one.transform.localToWorldMatrix).min.y;

    /// <summary>Begins with an object as it is now; null if its mesh cannot be melted.</summary>
    /// <param name="one">The object.</param>
    /// <param name="mesh">What the scene draws of it.</param>
    internal static Melting Of(MeltableObject one, MeshInstance3D mesh) => HeatTrial.TryBegin(one, out var trial) ? new Melting(one, trial, mesh) : null;

    /// <summary>Whether it is already further than a moment.</summary>
    internal bool IsPast(float seconds) => trial.IsPast(seconds);

    /// <summary>Goes on to a moment, for so many seconds of work. True while it has not come there.</summary>
    internal bool Run(List<RuptureHeater> heaters, float seconds, double budget)
    {
        bool more = trial.Run(heaters, seconds, budget);
        shine.Show(trial.Hot, one.glowLight, one.name, default);
        return more;
    }

    /// <summary>Draws it for this frame.</summary>
    internal void Paint()
    {
        if (!one.TryGetComponent<UnityEngine.Renderer>(out var like)) return;
        var looks = like.sharedMaterials;
        var place = one.transform.localToWorldMatrix;
        var mesh = trial.Hot.Mesh;
        for (int sub = 0; sub < mesh.subMeshCount && looks.Length > 0; sub++)
            UnityEngine.Graphics.RenderMesh(new UnityEngine.RenderParams(looks[Math.Min(sub, looks.Length - 1)]) { shadowCastingMode = like.shadowCastingMode }, mesh, sub, place);
        trial.Hot.Draw(place, like, false, one.glow);
    }

    /// <summary>The object is seen again as it is.</summary>
    public void Dispose()
    {
        hidden.Dispose();
        shine.Remove();
        trial.Dispose();
    }
}
#endif
