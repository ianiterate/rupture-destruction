#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>On top of what something is made of: what heat does to it, as a curve of the strength it has left and in a sentence.</summary>
[Tool]
public partial class MatterPanel : VBoxContainer
{
    const float Tall = 48f;     // px
    const int Steps = 48;

    readonly Control curve = new() { CustomMinimumSize = new Vector2(0f, Tall), TooltipText = "The share of its strength it has left (upright) against its temperature, degrees C (along)." };
    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>What it is about.</summary>
    public RuptureMatter Matter { get; set; }

    /// <summary>What it says of the heat.</summary>
    public string Says => says.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(new Label { Text = "What heat does to it" });
        curve.Draw += Curve;
        AddChild(curve);
        AddChild(says);
        AddChild(new HSeparator());
        Matter.Changed += Say;
        Say();
    }

    /// <inheritdoc />
    public override void _ExitTree() => Matter.Changed -= Say;

    void Say()
    {
        var limits = Matter.Numbers.Heat;
        says.Text = $"Softens from {limits.softens:0} degrees, gives way at {limits.fails:0}, {(limits.Melts ? $"melts from {limits.melts:0}" : "never melts")}. It takes on two thirds of a heat in {limits.seconds:0.#} s.";
        curve.QueueRedraw();
    }

    void Curve()
    {
        var limits = Matter.Numbers.Heat;
        float to = limits.Melts ? Mathf.Max(limits.melts, limits.fails) : limits.fails * 1.3f;
        var line = new Vector2[Steps + 1];
        for (int i = 0; i <= Steps; i++) line[i] = new Vector2(curve.Size.X * i / Steps, 1f + (curve.Size.Y - 2f) * (1f - limits.StrengthAt(to * i / Steps)));
        curve.DrawRect(new Rect2(Vector2.Zero, curve.Size), new Color(0f, 0f, 0f, 0.25f));
        curve.DrawPolyline(line, new Color(1f, 0.5f, 0.15f), 2f, true);
    }
}
#endif
