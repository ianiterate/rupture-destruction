using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>Where the light of the scene comes from: the brightest of its directional lights.</summary>
static class Sun
{
    const float WithNone = 0.35f;       // the share of the light that comes from above in a scene without one
    static readonly List<DirectionalLight3D> all = new();

    /// <summary>A node came into the scene.</summary>
    internal static void Entered(Node node) { if (node is DirectionalLight3D one && !all.Contains(one)) all.Add(one); }

    /// <summary>The way the light comes from now, and its share of all the light there is.</summary>
    internal static Vector4 Now
    {
        get
        {
            DirectionalLight3D best = null;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var one = all[i];
                if (!GodotObject.IsInstanceValid(one)) { all.RemoveAt(i); continue; }
                if (!one.IsVisibleInTree() || one.LightEnergy <= 0f || one.SkyMode == DirectionalLight3D.SkyModeEnum.SkyOnly) continue;
                if (best is null || one.LightEnergy > best.LightEnergy) best = one;
            }

            if (best is null) return new Vector4(0f, 1f, 0f, WithNone);
            var from = best.GlobalBasis.Z.Normalized();
            return new Vector4(from.X, from.Y, from.Z, 1f);
        }
    }

    internal static void Forget() => all.Clear();
}
