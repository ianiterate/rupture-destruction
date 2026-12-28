#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

// The inspector of the scene's first tool: before the game runs, while it runs, and once its first button was pressed.
public partial class CheckPlugin
{
    async Task Playing()
    {
        RuptureTool tool = null;
        foreach (var child in EditorInterface.Singleton.GetEditedSceneRoot().GetChildren()) if (child is RuptureCharge one) tool = one;
        EditorInterface.Singleton.GetSelection().AddNode(tool);
        EditorInterface.Singleton.EditNode(tool);
        await Wait(1); Shoot("play_before");
        var panel = Find<PlayPanel>(EditorInterface.Singleton.GetInspector());
        GD.Print("CHECK before: ", panel.Says);
        EditorInterface.Singleton.PlayCurrentScene();
        string first = panel.Says;
        for (int i = 0; i < 60 && (panel.Says == first || panel.Says.Length == 0); i++) await Wait(0.5);
        await Wait(1); Shoot("play_running");
        GD.Print("CHECK running: ", panel.Says);
        Find<Button>(panel).EmitSignal(BaseButton.SignalName.Pressed);
        await Wait(1.5); Shoot("play_pressed");
        GD.Print("CHECK pressed: ", panel.Says);
        foreach (var child in EditorInterface.Singleton.GetEditedSceneRoot().GetChildren())
        {
            if (child is not RuptureObject one) continue;
            EditorInterface.Singleton.EditNode(one);
            await Wait(1.5); Shoot("play_object");
            GD.Print($"CHECK {one.Name}: ", Find<PlayPanel>(EditorInterface.Singleton.GetInspector()).Says);
        }

        EditorInterface.Singleton.StopPlayingScene();
        await Wait(1);
    }
}
#endif
