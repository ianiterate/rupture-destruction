#if TOOLS
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>Under a building's bake in the inspector: what its parts carry, as colours over it, and parts taken away to see what the others carry then.</summary>
[Tool]
public partial class LoadPanel : VBoxContainer
{
    static bool wanted = true;      // (for every building, until the editor is closed)

    readonly CheckBox shown = new() { Text = "Preview loads", ButtonPressed = wanted, TooltipText = "Colours the building by what each part carries: green no more than it was made for, yellow half way to its limit, red at its limit or over it. Outlined in white: taken away. Outlined in red: falls at once. The game does not have to run." };
    readonly Button picking = new() { Text = "Take parts away", ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Click a column, wall or floor in the 3D view to take it away, and see what the others then carry. Click it again to put it back. Nothing in the scene changes." };
    readonly Button back = new() { Text = "Put back", Disabled = true, TooltipText = "The whole building again." };
    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    readonly HBoxContainer row = new();
    LoadPreview preview;
    (int edits, RuptureStructure structure, int size) made;

    /// <summary>The building it is for.</summary>
    public RuptureBuilding Building { get; set; }

    /// <summary>What it says of the loads.</summary>
    public string Says => says.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        shown.Toggled += Want;
        back.Pressed += PutBack;
        row.AddChild(picking);
        row.AddChild(back);
        foreach (var one in new Control[] { shown, row, says, new HSeparator() }) AddChild(one);
        WorkOut();
    }

    /// <inheritdoc />
    public override void _ExitTree() => End();

    // (Another setting, or baked anew: other loads.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (IsInstanceValid(Building) && made != Now()) WorkOut();
    }

    (int edits, RuptureStructure structure, int size) Now() => (Building.Edits, Building.Structure, Building.Structure?.Data?.Length ?? 0);

    void Want(bool on)
    {
        wanted = on;
        if (!on) picking.ButtonPressed = false;
        WorkOut();
    }

    void WorkOut()
    {
        bool same = made.structure == Building.Structure && made.size == Now().size;
        var gone = same && preview != null ? new List<int>(preview.Trial.Gone) : new List<int>();
        End();
        made = Now();
        Visible = made.size > 0;
        if (wanted && Visible) preview = LoadPreview.Of(Building, gone);
        Say();
    }

    void Say()
    {
        row.Visible = preview != null;
        back.Disabled = preview == null || preview.Trial.Gone.Count == 0;
        says.Visible = wanted;
        says.Text = preview?.Trial.Text() ?? "Switch on Strain, under Carrying Its Load, to see what each part carries.";
        says.Modulate = preview is { Trial.Over: > 0 } ? new Color(1f, 0.75f, 0.35f) : Colors.White;
    }

    /// <summary>A click in the 3D view: takes the part away that it is on, or puts it back.</summary>
    /// <param name="from">Where the eye is, in the world.</param>
    /// <param name="way">The way to what was clicked.</param>
    /// <returns>Whether the click was for this.</returns>
    public bool Pick(Vector3 from, Vector3 way)
    {
        if (preview == null || !picking.ButtonPressed) return false;
        if (preview.Toggle(from, way)) Say();
        return true;
    }

    /// <summary>Whether a click takes a part away.</summary>
    public bool Picking { get => picking.ButtonPressed; set => picking.ButtonPressed = value; }

    void PutBack()
    {
        preview?.Whole();
        Say();
    }

    void End()
    {
        preview?.Dispose();
        preview = null;
    }
}
#endif
