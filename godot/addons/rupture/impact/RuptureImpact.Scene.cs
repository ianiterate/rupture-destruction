using System;
using Godot;
using Rupture.Baked;

namespace Rupture.Editor;

// What the forecast asks of Godot.
public static partial class RuptureImpact
{
    const string MachineSetting = "rupture/impact/machine_factor";

    /// <summary>
    /// How many times slower the machine the game is made for is than an Apple M5 Pro, on which the forecast was measured. Kept in the
    /// project's settings (rupture/impact/machine_factor); 1 until it is set. <see cref="MachineFrom"/> finds it from a benchmark.
    /// </summary>
    public static float MachineFactor
    {
        get
        {
            return ProjectSettings.GetSetting(MachineSetting, 1f).AsSingle();
        }

        set
        {
            float factor = Math.Clamp(value, 0.1f, 50f);
            if (Mathf.IsEqualApprox(factor, MachineFactor)) return;
            // (At 1 it is as if it was never set.)
            ProjectSettings.SetSetting(MachineSetting, Mathf.IsEqualApprox(factor, 1f) ? default : factor);
            if (Engine.IsEditorHint()) ProjectSettings.Save();
        }
    }

    static Node Scene => Engine.GetMainLoop() is SceneTree tree ? tree.EditedSceneRoot ?? tree.Root : null;

    /// <summary>The most loose parts that may move at once in the open scene, or in the game that is played: as its RuptureLimits says.</summary>
    internal static int BodiesInScene => Scene is { } scene && Engine.IsEditorHint() && RuptureChecker.Under<RuptureLimits>(scene) is { } limits ? limits.Asks<RuptureManager>().maxBodies : BakedBuilding.MaxBodies;

    /// <summary>What a building would cost as it is set now.</summary>
    /// <param name="building">The building. It need not be baked.</param>
    /// <param name="copies">How many of them the level holds.</param>
    /// <param name="falling">How many come down at the same time.</param>
    /// <returns>The forecast, or null if the building has no parts.</returns>
    public static ImpactReport Forecast(RuptureBuilding building, int copies = 1, int falling = 1)
        => Forecast(new ImpactPlan { building = building, copies = copies, falling = falling });

    /// <summary>How many of a building stand in the open scene, or in the game that is played: the copies that share its bake.</summary>
    /// <param name="building">The building, or null.</param>
    /// <param name="baked">Its bake, or null.</param>
    /// <returns>The number of them, 0 if there is none.</returns>
    public static int CopiesInScene(RuptureBuilding building, BakedStructure baked)
    {
        if (!baked) baked = building?.Structure?.Read();
        if (!baked) return building == null ? 0 : 1;
        return Scene is { } scene ? Copies(scene, baked) : 0;
    }

    static int Copies(Node under, BakedStructure baked)
    {
        int count = under is RuptureBuilding { Structure: { } its } && its.Read() == baked ? 1 : 0;
        foreach (var child in under.GetChildren()) count += Copies(child, baked);
        return count;
    }
}
