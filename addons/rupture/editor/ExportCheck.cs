#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>Says so when an export takes in a building that is not baked: in an exported game nothing bakes itself, so it would stand there and never break.</summary>
[Tool]
public partial class ExportCheck : EditorExportPlugin
{
    /// <inheritdoc />
    public override string _GetName() => "Rupture";

    /// <inheritdoc />
    public override void _ExportFile(string path, string type, string[] features)
    {
        if (type != nameof(PackedScene) || GD.Load(path) is not PackedScene scene) return;
        foreach (string name in NotBaked(scene))
            GD.PushWarning($"Rupture: {name} in {path} is not baked, so in this game it will not break. Open the scene, press Bake on it and save the scene.");
    }

    /// <summary>The buildings of a scene that have no bake.</summary>
    /// <param name="scene">The scene, not loaded into the tree.</param>
    /// <returns>Their names.</returns>
    internal static System.Collections.Generic.List<string> NotBaked(PackedScene scene)
    {
        var names = new System.Collections.Generic.List<string>();
        var state = scene.GetState();
        for (int node = 0; node < state.GetNodeCount(); node++)
        {
            bool building = false, baked = false;
            for (int i = 0; i < state.GetNodePropertyCount(node); i++)
            {
                var name = state.GetNodePropertyName(node, i);
                var value = state.GetNodePropertyValue(node, i);
                building |= name == "script" && value.AsGodotObject() is Script { ResourcePath: { } from } && from.EndsWith("/RuptureBuilding.cs", System.StringComparison.Ordinal);
                baked |= name == RuptureBuilding.PropertyName.Structure && value.AsGodotObject() != null;
            }

            if (building && !baked) names.Add(state.GetNodeName(node));
        }

        return names;
    }
}
#endif
