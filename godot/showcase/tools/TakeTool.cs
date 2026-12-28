using Godot;

namespace Rupture.Showcase;

/// <summary>Takes a part of a building away without a blow, to see where its load goes.</summary>
public partial class TakeTool : HandTool
{
    /// <inheritdoc />
    internal override string Title => "Take away";

    /// <inheritdoc />
    internal override string Hint => "Click: that part is gone, and nothing pushed it";

    /// <inheritdoc />
    protected override string[] First => [nameof(Reach)];

    /// <summary>How much goes at once, m.</summary>
    [Export(PropertyHint.Range, "0.1,2,0.05")]
    [Says("How much goes at once: all within this far of where it points, m.")]
    public float Reach { get; set; } = 0.5f;

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        if (!aim.Met) return;
        foreach (var building in In.Buildings) building.Remove(aim.Point, Reach);
    }
}
