#if TOOLS
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>What Rupture adds to Godot's inspector: a panel on top of a building, of an object and of a zone, and a tooltip on every setting.</summary>
[Tool]
public partial class BuildingInspector : EditorInspectorPlugin
{
    // While Godot makes an editor for us it asks every plugin again, this one too.
    bool making;

    /// <summary>What shows the heat of the open scene.</summary>
    internal HeatPreview Heat { get; set; }

    /// <summary>What shows the pieces of an object.</summary>
    internal ObjectPreview Pieces { get; set; }

    /// <summary>What changes the open scene.</summary>
    internal SceneEdits Edits { get; set; }

    /// <summary>Where the cost of a building is worked out.</summary>
    internal ImpactDock Impact { get; set; }

    /// <summary>The line to the game that is played.</summary>
    internal PlayLink Game { get; set; }

    /// <summary>The loads of the building that was looked at last.</summary>
    internal LoadPanel Loads { get; private set; }

    /// <inheritdoc />
    public override bool _CanHandle(GodotObject @object) => SourceWords.IsOurs(@object) || ObjectPreview.ObjectOf(@object) != null;

    /// <inheritdoc />
    public override void _ParseBegin(GodotObject @object)
    {
        if (@object is IPlayed) AddCustomControl(new PlayPanel { About = (Node)@object, Game = Game });
        if (ObjectPreview.ObjectOf(@object) is { } one) AddCustomControl(new ObjectPanel { Broken = one, Pieces = Pieces, Edits = Edits });
        if (@object is RuptureMatter matter) AddCustomControl(new MatterPanel { Matter = matter });
        if (@object is RuptureFlame or RuptureMeltable) AddCustomControl(new HeatPanel { About = (Node3D)@object, Preview = Heat });
        if (@object is RuptureZone zone) AddCustomControl(new FieldPanel { Zone = zone });
        if (@object is not RuptureBuilding building) return;
        AddCustomControl(new BakePanel { Building = building });
        AddCustomControl(new ImpactLine { Building = building, Dock = Impact });
        Loads = new LoadPanel { Building = building };
        AddCustomControl(Loads);
    }

    /// <inheritdoc />
    public override bool _ParseProperty(GodotObject @object, Variant.Type type, string name, PropertyHint hintType, string hintString, PropertyUsageFlags usageFlags, bool wide)
    {
        if (making) return false;
        string says = @object switch { RuptureNode node => node.Describe(name), RuptureMatter => RuptureMatter.Describe(name), _ => null } ?? SourceWords.Of(@object, name);
        if (says == null) return false;
        // (The very editor Godot would have made, with a tooltip on it.)
        making = true;
        EditorProperty editor;
        try { editor = EditorInspector.InstantiatePropertyEditor(@object, type, name, hintType, hintString, (uint)usageFlags, wide); }
        finally { making = false; }
        if (editor == null) return false;
        editor.TooltipText = says;
        AddPropertyEditor(name, editor);
        // (What it can bring down, under the last of the two that shows.)
        if (@object is RuptureBuilding { Structure.Data.Length: > 0 } bricks && name == (bricks.Asks<Baked.BakedBuilding>().looseBricksFall ? "bricks_stick_out" : "loose_bricks_fall") && bricks.Structure.Read() is { } brick)
            AddCustomControl(new Label { Text = BrickCount.Of(brick).Describe(), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        if (@object is RuptureWallLayer layer && Unset(layer, name) is { } unset) AddCustomControl(new Label { Text = unset, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        // (What of it is merged, what is not and why: right under the setting.)
        if (@object is RuptureBuilding { Structure.Data.Length: > 0 } building && name == "merge_draws" && building.Asks<Baked.BakedBuilding>().mergeDraws && building.Structure.Read() is { } baked)
            AddCustomControl(new Label { Text = UnmergedParts.Of(baked).Describe(), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        return true;
    }

    // What a setting of a layer means that is left empty or at 0.
    static string Unset(RuptureWallLayer layer, string setting) => setting switch
    {
        nameof(RuptureWallLayer.Thickness) when layer.Thickness <= 0f => LayerWords.Rest,
        nameof(RuptureWallLayer.Matter) when layer.Matter == null => LayerWords.NoMaterial,
        nameof(RuptureWallLayer.Joints) when layer.Joints == null => LayerWords.NoJoints(layer.Matter?.Named().behaviour == BreakBehaviour.Masonry),
        _ => null,
    };
}
#endif
