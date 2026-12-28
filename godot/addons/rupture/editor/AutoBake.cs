#if TOOLS
using System;
using Godot;

namespace Rupture.EditorSide;

/// <summary>Bakes what was never baked as the game is started from the editor. After a change to the parts one still presses Bake.</summary>
static class AutoBake
{
    /// <summary>Whether it does, in the project's settings. On unless it is turned off.</summary>
    internal const string Setting = "rupture/editor/bake_when_missing";

    /// <summary>Puts the setting in the project's settings.</summary>
    internal static void Offer()
    {
        if (!ProjectSettings.HasSetting(Setting)) ProjectSettings.SetSetting(Setting, true);
        ProjectSettings.SetInitialValue(Setting, true);
        ProjectSettings.SetAsBasic(Setting, true);
    }

    /// <summary>Bakes every building of the open scene that has no bake, and saves the scene.</summary>
    /// <returns>How many it baked.</returns>
    internal static int BakeMissing()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        if (root == null || !ProjectSettings.GetSetting(Setting, true).AsBool()) return 0;
        int baked = 0;
        foreach (var building in root.FindChildren("*", nameof(Node3D), true, false)) baked += Bake(building as RuptureBuilding) ? 1 : 0;
        baked += Bake(root as RuptureBuilding) ? 1 : 0;
        if (baked > 0 && root.SceneFilePath.Length > 0) EditorInterface.Singleton.SaveScene();
        return baked;
    }

    static bool Bake(RuptureBuilding building)
    {
        if (building is not { Structure: null } || building.GetChildCount() == 0) return false;
        try
        {
            SavedBeside.KeepBake(building);
            GD.Print($"Rupture: baked {building.Name}, which had not been baked. {building.Structure.Summary}");
            return true;
        }
        catch (InvalidOperationException e)
        {
            GD.PushWarning($"Rupture: {e.Message}");
            return false;
        }
    }
}
#endif
