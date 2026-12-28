#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

// The heat preview: what the panel says, what sags and melts in the 3D view, that the scene itself is left alone, and that all is put back.
public partial class CheckPlugin
{
    async Task Heat()
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        var preview = Find<HeatPreview>(GetTree().Root) ?? throw new System.InvalidOperationException("there is no heat preview");
        var eye = EditorInterface.Singleton.GetEditorViewport3D().GetCamera3D();
        eye.LookAtFromPosition(new Vector3(14f, 6f, 20f), new Vector3(7f, 2.5f, 0f));
        foreach (string name in new[] { "Fire", "TorchBeam", "Column", "Beam" })
        {
            var one = root.GetNode<Node3D>(name);
            EditorInterface.Singleton.GetSelection().Clear();
            EditorInterface.Singleton.GetSelection().AddNode(one);
            EditorInterface.Singleton.EditNode(one);
            await Wait(1);
            GD.Print($"CHECK {name}: ", Find<HeatPanel>(EditorInterface.Singleton.GetInspector())?.Says.Replace("\n", " / "));
        }

        foreach (var flame in root.GetChildren()) if (flame is RuptureFlame one) one.Enabled = true;
        await Wait(0.6); Shoot("heat_0");
        string before = Told(root);
        foreach (float seconds in new[] { 8f, 20f })
        {
            preview.Show(seconds);
            await Wait(0.6);
            for (int i = 0; i < 100 && preview.IsWorking; i++) await Wait(0.3);
            await Wait(0.5); Shoot($"heat_{seconds:0}");
            GD.Print($"CHECK after {seconds} s: working {preview.IsWorking}, ", Find<HeatPanel>(EditorInterface.Singleton.GetInspector()).Says.Replace("\n", " / "));
            foreach (string name in new[] { "Beam", "Bracket", "Column", "Ball" }) GD.Print($"CHECK   {name}: lowest {preview.LowestOf(root.GetNode<RuptureMeltable>(name)):0.00} m, melted {preview.MeltedOf(root.GetNode<RuptureMeltable>(name)):P0}");
        }

        string[] was = before.Split('\n'), now = Told(root).Split('\n');
        GD.Print("CHECK the scene is as it was during the preview: ", was.Length, " ", now.Length, " ", string.Join(" | ", System.Linq.Enumerable.Take(System.Linq.Enumerable.Except(now, was), 6)));
        preview.Show(0f);
        await Wait(0.6); Shoot("heat_after");
        GD.Print("CHECK the scene is as it was after it: ", before == Told(root), ", lowest of the beam ", preview.LowestOf(root.GetNode<RuptureMeltable>("Beam")));
    }

    // Everything that is stored of every node: what a save would write.
    static string Told(Node root)
    {
        var all = new System.Text.StringBuilder();
        foreach (var node in root.FindChildren("*", "", true, false))
            foreach (var one in node.Owner == null ? new Godot.Collections.Array<Godot.Collections.Dictionary>() : node.GetPropertyList())
                if ((one["usage"].AsInt64() & (long)PropertyUsageFlags.Storage) != 0) all.Append(node.Name).Append(one["name"]).Append(node.Get(one["name"].AsStringName())).Append('\n');
        return all.ToString();
    }
}
#endif
