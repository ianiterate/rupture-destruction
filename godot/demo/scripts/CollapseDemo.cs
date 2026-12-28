using Godot;
using Rupture.Baked;

namespace Rupture.Demo;

/// <summary>A baked building brought down on command with <see cref="RuptureBuilding.Collapse(float, float, CollapseOrder, int)"/>, in three orders, and put back.</summary>
public partial class CollapseDemo : DemoStage
{
    RuptureBuilding building;

    /// <summary>How long the collapse takes from the first piece to the last, s.</summary>
    [Export] public float Seconds { get; set; } = 3f;

    /// <inheritdoc />
    protected override string Keys => "1  Collapse from the bottom up\n2  Collapse from the top down\n3  Collapse the weakest pieces first\n4  Put it back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Standing: {building.StandingShare:P0} of the building";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        building = Thing<RuptureBuilding>();
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) building.Collapse(1f, Seconds, CollapseOrder.BottomUp, 1);
        if (key == 2) building.Collapse(1f, Seconds, CollapseOrder.TopDown, 1);
        if (key == 3) building.Collapse(1f, Seconds, CollapseOrder.WeakestFirst, 1);
        if (key == 4) RuptureBuilding.RestoreAll();
    }
}
