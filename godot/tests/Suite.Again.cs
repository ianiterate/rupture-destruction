using System.Threading.Tasks;
using Godot;
using Rupture.Bench;

namespace Rupture.Tests;

/// <content>Things that are taken out of the scene and put in again: moved to another parent, or kept in a pool by the game.</content>
public partial class Suite
{
    /// <summary>An object breaks again, whole, also when it goes to another parent within one step.</summary>
    [Test]
    public async Task ObjectBeginsAnewInAnotherPlace()
    {
        Ground();
        var other = new Node3D { Name = "Other", Position = new Vector3(10f, 0f, 0f) };
        AddChild(other);
        foreach (bool moves in new[] { false, true })
        {
            var column = Column();
            column.Moves = moves;
            Enter(column, new Vector3(0f, 0f, moves ? 10f : 0f));
            await UntilCut(column);
            var shown = (MeshInstance3D)column.FindChildren("*", nameof(MeshInstance3D), true, false)[0];
            uint layers = shown.Layers;
            column.Break(column.GlobalPosition + Vector3.Up, Vector3.Right);
            await Steps(2);
            Check(column.IsBroken && shown.Layers == 0, "it broke");
            column.Reparent(other, false);
            await UntilCut(column);
            Check(!column.IsBroken && shown.Layers == layers, $"it is whole again and seen: {shown.Layers} of {layers}");
            Check(Mathf.Abs(column.Live.transform.position.x - 10f) < 0.5f, $"it is where it was put: {column.Live.transform.position}");
            column.Break(column.GlobalPosition + Vector3.Up, Vector3.Right);
            await Steps(2);
            Check(column.IsBroken && shown.Layers == 0, "and it breaks there");
        }
    }

    /// <summary>A building that was kept out of the scene for a while breaks once it is back.</summary>
    [Test]
    public async Task BuildingBeginsAnew()
    {
        Ground();
        var frame = Stand(Frame());
        await Steps(3);
        RemoveChild(frame);
        await Steps(3);
        Check(!frame.Live, "out of the scene there is nothing of it");
        AddChild(frame);
        await Steps(3);
        Check(frame.Live && frame.StandingShare > 0.99f, "it stands again");
        Check(frame.RemoveBox(new Transform3D(Basis.Identity, new Vector3(-2f, 1.5f, 0f)), new Vector3(1f, 0.3f, 6f)) > 0f, "and what is cut from it goes");
    }

    /// <summary>So do the tools, a watcher, and what is told of a body.</summary>
    [Test]
    public async Task ToolsBeginAnew()
    {
        var watcher = new RuptureWatcher();
        int blew = 0;
        watcher.Exploded += (_, _, _) => blew++;
        var charge = new RuptureCharge { Name = "Charge" };
        var body = Ball(new Vector3(0f, 5f, 0f), Vector3.Zero);
        var dentable = new RuptureDentable { Name = "Dentable" };
        body.AddChild(dentable);
        foreach (var one in new Node[] { watcher, charge }) AddChild(one);
        await Steps(3);
        foreach (var one in new Node[] { watcher, charge, body }) { RemoveChild(one); AddChild(one); }
        await Steps(3);
        charge.Explode();
        await Steps(2);
        Check(blew == 1, $"the charge goes off and the watcher hears it once: {blew}");
        Check(dentable.Live, "and the body dents");
    }

    /// <summary>A word of the benchmark's that lacks its value is left out, and the others hold.</summary>
    [Test]
    public static void BenchmarkLeavesOutAWordWithoutItsValue()
    {
        var bench = new RuptureBench();
        BenchWords.Read(bench, ["--pieces", "--seconds", "4", "--rubble"]);
        Check(bench.Pieces == 30 && Mathf.IsEqualApprox(bench.Seconds, 4f) && bench.Rubble.Length > 1, $"{bench.Pieces}, {bench.Seconds}, {bench.Rubble.Length}");
        bench.Free();
    }
}
