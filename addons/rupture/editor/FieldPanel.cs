#if TOOLS
using System;
using System.Linq;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>On top of a zone in the inspector: a slider that runs it, and what it does to the buildings it reaches, as colours over them.</summary>
[Tool]
public partial class FieldPanel : VBoxContainer
{
    const float Longest = 60f, WithoutEnd = 10f;     // s that the slider goes to: at most, and for a zone that does not end by itself

    readonly Label does = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    readonly CheckBox shown = new() { Text = "Preview field", TooltipText = "Shows what the zone does without the game running. Move the slider to see it so many seconds after it begins: how far its wave has come, and how much each part of a building has got of what it can take. Green: hardly anything. Yellow: halfway. Red: it breaks or gives way. Nothing in the scene changes." };
    readonly HSlider time = new() { Step = 0.02, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    readonly Label at = new() { CustomMinimumSize = new Vector2(56f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
    readonly HBoxContainer row = new();
    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    readonly HBoxContainer legend = new();
    readonly VBoxContainer unbaked = new();
    FieldPreview preview;
    int made, told;

    /// <summary>The zone it is for.</summary>
    public RuptureZone Zone { get; set; }

    /// <summary>What it says the zone does as it is set.</summary>
    public string Does => does.Text;

    /// <summary>What it says comes of the zone.</summary>
    public string Says => says.Text;

    /// <summary>Whether the preview is on.</summary>
    public bool On { get => shown.ButtonPressed; set => shown.ButtonPressed = value; }

    /// <summary>How long after its beginning the zone is shown, s.</summary>
    public double At { get => time.Value; set => time.Value = value; }

    /// <inheritdoc />
    public override void _Ready()
    {
        shown.Toggled += _ => Begin();
        time.ValueChanged += _ => Run();
        row.AddChild(time);
        row.AddChild(at);
        foreach (var (colour, means) in new[] { (LoadColour.Easy, "Holds"), (LoadColour.Near, "Halfway"), (LoadColour.Over, "Breaks") })
        {
            legend.AddChild(new ColorRect { Color = new Color(colour.r, colour.g, colour.b), CustomMinimumSize = new Vector2(12f, 12f), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            legend.AddChild(new Label { Text = means, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        }

        foreach (var one in new Control[] { does, shown, row, legend, says, unbaked, new HSeparator() }) AddChild(one);
        Tell();
        Begin();
    }

    /// <inheritdoc />
    public override void _ExitTree() => End();

    // (Another setting, or something moved: it does something else.)
    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(Zone)) return;
        if (told != Zone.Edits) Tell();
        if (preview != null && made != Now()) Begin();
    }

    // What it does as it is set, and what it waits for.
    void Tell()
    {
        told = Zone.Edits;
        var field = Zone.Asks<RuptureField>();
        does.Text = FieldWords.Of(field) + (field.fromStart ? "\nTo set it off yourself, turn From Start off." : "\nIt waits to be set off, with Fire() from a script or a signal. To have it act by itself, turn From Start on.");
    }

    int Now()
    {
        var sum = default(HashCode);
        sum.Add(Zone.Edits);
        sum.Add(Zone.GlobalTransform);
        foreach (var child in Zone.GetChildren()) if (child is Node3D point) sum.Add(point.Position);
        if (SceneEdits.Root is { } root) Add(root, ref sum);
        return sum.ToHashCode();
    }

    static void Add(Node under, ref HashCode sum)
    {
        if (under is RuptureBuilding building)
        {
            sum.Add(building.Edits);
            sum.Add(building.GlobalTransform);
            sum.Add(building.Structure?.Data?.Length ?? 0);
        }

        foreach (var child in under.GetChildren()) Add(child, ref sum);
    }

    void Begin()
    {
        End();
        row.Visible = says.Visible = legend.Visible = unbaked.Visible = On;
        foreach (var old in unbaked.GetChildren()) old.QueueFree();
        if (!On || SceneEdits.Root is not { } root) return;
        made = Now();
        preview = new FieldPreview(Zone, root);
        foreach (var building in preview.Unbaked) Offer(building);
        time.MaxValue = float.IsFinite(preview.Ends) ? Mathf.Clamp(Mathf.Ceil(preview.Ends * 10f) / 10f, 0.1f, Longest) : WithoutEnd;
        Run();
    }

    // A building that is not baked yet has no parts to colour: it is said, with the button that bakes it.
    void Offer(RuptureBuilding building)
    {
        var note = new Label { Text = $"{building.Name} is not baked yet: bake it to see what the zone does to it.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        var bake = new Button { Text = $"Bake {building.Name}" };
        bake.Pressed += () =>
        {
            try { SavedBeside.KeepBake(building); }
            catch (Exception e) when (e is InvalidOperationException or OperationCanceledException) { note.Text = e.Message; }
        };
        unbaked.AddChild(note);
        unbaked.AddChild(bake);
    }

    void Run()
    {
        if (preview == null) return;
        preview.Show((float)time.Value);
        at.Text = $"{time.Value:0.00} s";
        says.Text = preview.Text();
        says.Visible = says.Text.Length > 0;
        legend.Visible = preview.Trials.Any();
    }

    void End()
    {
        preview?.Dispose();
        preview = null;
    }
}
#endif
