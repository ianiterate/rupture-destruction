#if TOOLS
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;

namespace Rupture.EditorCheck;

// Whether the window with the versions opened by itself (it does when plugin.cfg names an older version than GitHub's), and how it looks.
public partial class CheckPlugin
{
    async Task Updates()
    {
        await Wait(6);
        var window = Find<UpdateDialog>(EditorInterface.Singleton.GetBaseControl()) ?? throw new System.InvalidOperationException("there is no window for updates");
        GD.Print("CHECK updates: open by itself: ", window.Visible);
        window.Open();
        await Wait(1);
        window.GetViewport().GetTexture().GetImage().SavePng(folder + "/updates.png");
        Shoot("updates_editor");
    }
}
#endif
