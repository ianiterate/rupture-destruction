#if TOOLS
using System;
using System.Threading.Tasks;
using Godot;
using Rupture.Editor;

namespace Rupture.EditorSide;

/// <summary>
/// Which version of Rupture this is and whether there is a newer one: Rupture > Updates above the 3D view. It opens by itself once for each
/// newer version, unless that is turned off in it.
/// </summary>
[Tool]
public partial class UpdateDialog : AcceptDialog
{
    const string Address = "https://raw.githubusercontent.com/ianiterate/rupture-destruction/godot-addon/addons/rupture/plugin.cfg";
    const string Zip = "https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip";
    const string HowTo = "Download it, put its addons/rupture in the place of yours and build again. Then install the AI skills again, if you use them.";

    UpdateCheck check;
    Label words;
    Button download, look;
    CheckBox on;

    /// <summary>Makes it.</summary>
    /// <param name="installed">The version that is installed.</param>
    /// <returns>It.</returns>
    internal static UpdateDialog For(string installed)
    {
        var made = new UpdateDialog { Title = "Rupture Updates", OkButtonText = "Close", Exclusive = false };
        made.check = new UpdateCheck(installed, new Notes(), () => UpdateCheck.Download(Address));
        made.Fill();
        return made;
    }

    /// <summary>Looks, if it is on and a day has gone by, and opens if there is something new.</summary>
    /// <returns>Done when it has looked.</returns>
    internal async Task LookByItself()
    {
        // (Without a window there is nobody to tell.)
        if (DisplayServer.GetName() == "headless" || !check.IsDue(DateTime.UtcNow)) return;
        bool read = await check.Look(DateTime.UtcNow);
        if (read && IsInstanceValid(this) && IsInsideTree() && check.TellOnce()) Open();
    }

    /// <summary>Shows it.</summary>
    internal void Open()
    {
        Show(null);
        PopupCentered();
    }

    void Fill()
    {
        const float Width = 420f;
        float wide = Width * EditorInterface.Singleton.GetEditorScale();
        var all = new VBoxContainer();
        AddChild(all);
        words = Text(all, wide);
        var row = new HBoxContainer();
        all.AddChild(row);
        Press(row, "What's New", () => OS.ShellOpen(UpdateCheck.Releases));
        download = Press(row, "Download", () => OS.ShellOpen(Zip));
        look = Press(row, "Look Now", LookNow);
        on = new CheckBox { Text = UpdateCheck.SwitchWords, ButtonPressed = check.On };
        on.Toggled += pressed => check.On = pressed;
        all.AddChild(on);
        var small = Text(all, wide);
        small.Text = UpdateCheck.PrivacyWords;
        small.Modulate = new Color(1f, 1f, 1f, 0.6f);
    }

    static Label Text(Node under, float wide)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(wide, 0f) };
        under.AddChild(label);
        return label;
    }

    static Button Press(Node under, string text, Action does)
    {
        var button = new Button { Text = text };
        button.Pressed += does;
        under.AddChild(button);
        return button;
    }

    async void LookNow()
    {
        look.Disabled = true;
        bool read = await check.Look(DateTime.UtcNow);
        if (!IsInstanceValid(this)) return;
        look.Disabled = false;
        Show(read ? null : "The newest version could not be read. Is there a network?");
    }

    void Show(string problem)
    {
        words.Text = problem ?? (check.IsBehind ? $"{check.Words}\n{HowTo}" : check.Words);
        download.Visible = check.IsBehind;
        on.SetPressedNoSignal(check.On);
    }

    // For all projects of who uses this computer.
    sealed class Notes : IUpdateNotes
    {
        const string Section = "updates";

        static string Path => EditorInterface.Singleton.GetEditorPaths().GetConfigDir().PathJoin("rupture.cfg");

        public string Read(string name)
        {
            using var file = new ConfigFile();
            return file.Load(Path) == Error.Ok ? file.GetValue(Section, name, string.Empty).AsString() : string.Empty;
        }

        public void Write(string name, string text)
        {
            using var file = new ConfigFile();
            _ = file.Load(Path);
            file.SetValue(Section, name, text);
            _ = file.Save(Path);
        }
    }
}
#endif
