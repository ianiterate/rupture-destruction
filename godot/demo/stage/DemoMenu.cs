using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>The list of demo scenes. Click one, or press the number of one of the first ten (0 for the tenth); Esc in a demo comes back here.</summary>
public partial class DemoMenu : Control
{
    /// <summary>The scene that holds the list.</summary>
    internal const string Scene = "res://demo/demos.tscn";

    static readonly (string scene, string title, string about)[] all =
    {
        ("wrecking_ball", "Wrecking ball", "A baked building, a crane, a gun and explosions."),
        ("column", "Column", "A mesh that breaks with no bake, three ways."),
        ("glass", "Glass", "Panes that shatter in a web or in shards."),
        ("collapse", "Collapse", "A building brought down on command."),
        ("blade", "Blade", "Cutting along a plane."),
        ("bomb", "Bomb", "A blast with a reach and a shield."),
        ("replay", "Replay", "A break recorded, rewound and played again."),
        ("carve", "Carve", "Holes cut with a shape."),
        ("animated", "Animated", "Skinned meshes broken while they move."),
        ("tower", "Tower", "Twelve storeys, a wrecking ball, charges, and a collapse on command."),
        ("patterns", "Patterns", "Twelve ways to cut the same slab."),
        ("forces", "Wind and vortex", "Forces that move what is loose."),
        ("damage", "Damage", "Blows that add up, pieces that break again or fade away."),
        ("bridge", "Bridge", "Foundations that hold a span up, and a break kept in a box."),
        ("activator", "Activator", "Breaking along a path with nothing striking."),
        ("dominoes", "Dominoes", "A row of towers and one blow."),
        ("shockwave", "Shockwave", "A field: a wave that runs through a street."),
        ("earthquake", "Earthquake", "A field: the ground shakes, and each building answers at its own rate."),
        ("heat", "Heat", "Steel that bows, sags and melts."),
        ("house", "House", "A brick house, a gun, a saw, a charge and a falling wall."),
        ("carpark", "Car park", "Columns taken away one by one, and what the others then carry."),
        ("objects", "Objects", "Columns, a vase, a pane and a crate, and a saw to run through them."),
    };

    /// <summary>The scenes of the demos, in the order of the list.</summary>
    internal static IEnumerable<string> Scenes => all.Select(one => $"res://demo/{one.scene}.tscn");

    /// <summary>Goes back to the list if the key is Esc.</summary>
    /// <param name="key">A key that was pressed.</param>
    /// <param name="demo">The demo that plays.</param>
    internal static void BackOn(InputEventKey key, Node demo) { if (key.Keycode == Key.Escape) demo.GetTree().ChangeSceneToFile(Scene); }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var back = new ColorRect { Color = new Color(0.09f, 0.1f, 0.13f) };
        back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(back);
        var middle = new MarginContainer();
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in new[] { "left", "right", "top", "bottom" }) middle.AddThemeConstantOverride($"margin_{side}", side is "left" or "right" ? 120 : 12);
        AddChild(middle);
        var list = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        list.AddThemeConstantOverride("separation", 1);
        middle.AddChild(list);
        var heading = new Label { Text = "Rupture demos" };
        heading.AddThemeFontSizeOverride("font_size", 34);
        list.AddChild(heading);
        list.AddChild(new Label { Text = "Click a demo, or press the number of one of the first ten. In a demo, Esc comes back here.", Modulate = new Color(0.8f, 0.83f, 0.87f) });
        for (int i = 0; i < all.Length; i++) list.AddChild(Row(i));
    }

    static HBoxContainer RowOf(Button button, string about)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        row.AddChild(button);
        row.AddChild(new Label { Text = about, Modulate = new Color(0.8f, 0.83f, 0.87f), SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true });
        return row;
    }

    HBoxContainer Row(int i)
    {
        string key = i < 10 ? $"{(i + 1) % 10}" : " ";
        var button = new Button { Text = $"{key}   {all[i].title}", Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(230f, 0f) };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += () => Open(i);
        return RowOf(button, all[i].about);
    }

    void Open(int i) => GetTree().ChangeSceneToFile($"res://demo/{all[i].scene}.tscn");

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: >= Key.Key0 and <= Key.Key9 } key) return;
        int i = (int)(key.Keycode - Key.Key0 + 9) % 10;     // (the tenth is on 0)
        if (i < all.Length) Open(i);
    }
}
