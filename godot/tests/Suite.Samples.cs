using System.Threading.Tasks;
using Godot;
using Rupture.Samples;

namespace Rupture.Tests;

// What the Rupture menu puts in a scene.
public partial class Suite
{
    /// <summary>The ready-made buildings can be baked as they are, stand, and come down.</summary>
    [Test]
    public async Task SampleBuildingsBakeAndStand()
    {
        Ground();
        var building = RuptureSamples.Building(2);
        var tower = RuptureSamples.Tower(3, 2, 2);
        building.BakeParts();
        tower.BakeParts();
        Enter(building, Vector3.Zero);
        Enter(tower, new Vector3(30f, 0f, 0f));
        await Steps(50);
        Check(building.StandingShare > 0.999f && tower.StandingShare > 0.999f, $"they stand: {building.StandingShare}, {tower.StandingShare}");
        int going = tower.Collapse();
        Check(going >= 3, $"it goes storey by storey: {going}");
        await Steps(400);
        Check(tower.StandingShare < 0.3f && building.StandingShare > 0.999f, $"only the one that was brought down: {tower.StandingShare}, {building.StandingShare}");
    }

    /// <summary>A building that nobody baked is baked as it starts, while a game is made.</summary>
    [Test]
    public async Task ForgottenBuildingIsBakedAsItStarts()
    {
        Ground();
        var building = RuptureSamples.Building(1);
        Enter(building, Vector3.Zero);
        await Steps(5);
        Check(building.Live && building.Structure != null, "it is in play");
    }

    /// <summary>The ready-made column and pane break when they are struck.</summary>
    [Test]
    public async Task SampleObjectsBreak()
    {
        Ground();
        var column = RuptureSamples.Column();
        var pane = RuptureSamples.Glass();
        Enter(column, Vector3.Zero);
        Enter(pane, new Vector3(5f, 0f, 0f));
        await UntilCut(column);
        await UntilCut(pane);
        Check(column.Mass is > 4000f and < 6500f, $"a column weighs what one of stone does: {column.Mass}");
        column.Break(new Vector3(0f, 2.6f, 0.3f), Vector3.Forward * 4f);
        pane.Break(new Vector3(5f, 1.2f, 0f), Vector3.Forward * 4f);
        await Steps(5);
        Check(column.LoosePieces > 5 && pane.LoosePieces > 10, $"into pieces: {column.LoosePieces}, {pane.LoosePieces}");
    }

    /// <summary>An export says which buildings were never baked.</summary>
    [Test]
    public static void ExportNamesWhatIsNotBaked()
    {
        var root = new Node3D { Name = "Level" };
        var baked = RuptureSamples.Building(1);
        baked.Name = "Baked";
        baked.BakeParts();
        var not = RuptureSamples.Building(1);
        not.Name = "Forgotten";
        foreach (var one in new[] { baked, not }) { root.AddChild(one); one.Owner = root; }
        var scene = new PackedScene();
        scene.Pack(root);
        var names = EditorSide.ExportCheck.NotBaked(scene);
        root.Free();
        Check(names.Count == 1 && names[0] == "Forgotten", $"only that one: {string.Join(", ", names)}");
    }
}
