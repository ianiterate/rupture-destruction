#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;
using Rupture.Samples;

namespace Rupture.EditorCheck;

// The scene check, on a scene that is given some faults: what it lists, that Fix puts it right, and that undo takes that back.
public partial class CheckPlugin
{
    async Task Dock()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        var dock = Find<CheckDock>(EditorInterface.Singleton.GetBaseControl()) ?? throw new System.InvalidOperationException("there is no check dock");
        dock.MakeVisible();
        dock.Check();
        await Wait(0.5); Shoot("check_well");
        GD.Print("CHECK dock, as it is: ", dock.Says);
        var column = RuptureSamples.Column();
        column.Set("pieces", 400);
        var body = new RigidBody3D { Name = "Ball", Freeze = true };
        body.AddChild(new RuptureStriker { Name = "Striker" });
        foreach (var one in new Node[] { column, body, new RuptureObject { Name = "Nothing" }, RuptureSamples.Building(1) }) { root.AddChild(one); one.Owner = root; foreach (var child in one.FindChildren("*", "", true, false)) child.Owner = root; }
        dock.Check();
        await Wait(1); Shoot("check_faults");
        GD.Print("CHECK dock, with faults: ", dock.Says);
        GD.Print("CHECK dock, fixed: ", dock.FixAll(), ", then ", dock.Says);
        await Wait(1); Shoot("check_fixed");
        GD.Print("CHECK ball frozen: ", body.Freeze);
        GetUndoRedo().GetHistoryUndoRedo(GetUndoRedo().GetObjectHistoryId(root)).Undo();
        GD.Print("CHECK ball frozen after undo: ", body.Freeze);
    }
}
#endif
