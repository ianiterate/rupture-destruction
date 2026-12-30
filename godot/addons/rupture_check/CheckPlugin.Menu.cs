#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

// Goes through the Rupture menu above the 3D view: every entry makes what it says, and undo takes it away again.
public partial class CheckPlugin
{
    async Task Menu()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        var list = (Find<CreateMenu>(EditorInterface.Singleton.GetBaseControl()) ?? throw new System.InvalidOperationException("there is no Rupture menu")).GetPopup();
        int before = root.GetChildCount();
        var eye = EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D();
        eye.LookAtFromPosition(new Vector3(0f, 9f, 24f), new Vector3(0f, 1f, 0f));
        list.GetParent<MenuButton>().ShowPopup();
        await Wait(0.5); Shoot("menu");
        list.Hide();
        for (int i = 0; i < list.ItemCount; i++)
        {
            if (list.IsItemSeparator(i)) continue;
            Select(null);
            string name = list.GetItemText(i);
            if (name.StartsWith("Benchmark", System.StringComparison.Ordinal) || name.StartsWith("Install", System.StringComparison.Ordinal) || name == "Updates") continue;
            Node on = name is "A Building" or "A Breakable Object" ? AMesh(root) : name == "Meltable" ? root.FindChildren("*", nameof(Node3D)) is { } all ? FirstObject(all) : null : null;
            if (on != null) { Select(on); await Wait(0.2); }
            list.EmitSignal(PopupMenu.SignalName.IdPressed, list.GetItemId(i));
            await Wait(0.3);
            var made = EditorInterface.Singleton.GetSelection().GetSelectedNodes();
            GD.Print($"CHECK menu {name}: {(made.Count == 1 ? $"{made[0].GetType().Name} {root.GetPathTo(made[0])}, {made[0].GetChildCount()} under it, owner {made[0].Owner?.Name}" : "nothing")}{Warnings(made)}");
            if (name.StartsWith("Sample", System.StringComparison.Ordinal)) Shoot("menu_" + name.Replace(' ', '_'));
            GetUndoRedo().GetHistoryUndoRedo(GetUndoRedo().GetObjectHistoryId(root)).Undo();
            await Wait(0.1);
            if (root.GetChildCount() != before) GD.Print($"CHECK menu {name}: undo left {root.GetChildCount() - before}");
        }
    }

    // The menu plays a benchmark of the object that is selected, and the open scene stays as it was.
    async Task Bench()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        var one = FirstObject(root.FindChildren("*", nameof(Node3D)));
        Select(one);
        await Wait(0.3);
        var list = Find<CreateMenu>(EditorInterface.Singleton.GetBaseControl()).GetPopup();
        for (int i = 0; i < list.ItemCount; i++) if (list.GetItemText(i) == "Benchmark Selected") list.EmitSignal(PopupMenu.SignalName.IdPressed, list.GetItemId(i));
        await Wait(1.0);
        GD.Print($"CHECK bench of {one.Name}: playing {EditorInterface.Singleton.IsPlayingScene()} {EditorInterface.Singleton.GetPlayingScene()}");
        await Wait(20.0);
        GD.Print($"CHECK bench: it plays on {EditorInterface.Singleton.IsPlayingScene()}");
        EditorInterface.Singleton.StopPlayingScene();
    }

    static string Warnings(Godot.Collections.Array<Node> made) => made.Count == 1 && made[0]._GetConfigurationWarnings() is { Length: > 0 } says ? $" (says: {says[0]})" : "";

    static MeshInstance3D AMesh(Node root)
    {
        foreach (var one in root.FindChildren("*", nameof(MeshInstance3D))) if (one.GetParent() is not RuptureNode) return (MeshInstance3D)one;
        return null;
    }

    static RuptureObject FirstObject(Godot.Collections.Array<Node> all)
    {
        foreach (var one in all) if (one is RuptureObject found) return found;
        return null;
    }

    static void Select(Node one)
    {
        EditorInterface.Singleton.GetSelection().Clear();
        if (one != null) EditorInterface.Singleton.GetSelection().AddNode(one);
    }
}
#endif
