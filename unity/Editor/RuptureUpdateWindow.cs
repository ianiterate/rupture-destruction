using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Window > Rupture > Updates: which version of Rupture is installed and whether there is a newer one. It opens by itself
    /// once for each newer version, unless that is turned off in it.
    /// </summary>
    public class RuptureUpdateWindow : EditorWindow
    {
        const string PackageName = "com.ianiterate.rupture";
        const string Address = "https://raw.githubusercontent.com/ianiterate/rupture-destruction/main/unity/package.json";

        UpdateCheck check;
        string problem;
        bool looking;

        UpdateCheck Check => check ??= Made();

        static UnityEditor.PackageManager.PackageInfo Package => UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(RuptureUpdateWindow).Assembly);

        /// <summary>Open the window.</summary>
        [MenuItem("Window/Rupture/Updates")]
        public static void Open()
        {
            var window = GetWindow<RuptureUpdateWindow>(true, "Rupture Updates");
            window.minSize = new Vector2(420f, 190f);
            window.Show();
        }

        [InitializeOnLoadMethod]
        static void LookByItself()
        {
            // (A build machine has nobody to tell.)
            if (!Application.isBatchMode) EditorApplication.delayCall += LookIfDue;
        }

        static async void LookIfDue()
        {
            var check = Made();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !check.IsDue(DateTime.UtcNow)) return;
            if (await check.Look(DateTime.UtcNow) && !EditorApplication.isPlayingOrWillChangePlaymode && check.TellOnce()) Open();
        }

        static UpdateCheck Made() => new(Package?.version, new Notes(), () => UpdateCheck.Download(Address));

        async Task LookNow()
        {
            looking = true;
            problem = await Check.Look(DateTime.UtcNow) ? null : "The newest version could not be read. Is there a network?";
            looking = false;
            Repaint();
        }

        void OnGUI()
        {
            GUILayout.Space(8f);
            GUILayout.Label(Check.Words, EditorStyles.boldLabel);
            if (Check.IsBehind) GUILayout.Label(HowTo(), EditorStyles.wordWrappedLabel);
            if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            GUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("What's New")) Application.OpenURL(UpdateCheck.Releases);
                if (GUILayout.Button("Open Package Manager")) UnityEditor.PackageManager.UI.Window.Open(PackageName);
                using (new EditorGUI.DisabledScope(looking))
                    if (GUILayout.Button(looking ? "Looking..." : "Look Now")) _ = LookNow();
            }
            GUILayout.FlexibleSpace();
            Check.On = EditorGUILayout.ToggleLeft(UpdateCheck.SwitchWords, Check.On);
            GUILayout.Label(UpdateCheck.PrivacyWords, EditorStyles.wordWrappedMiniLabel);
            GUILayout.Space(6f);
        }

        static string HowTo() => Package?.source == PackageSource.Git
            ? "Press Update on Rupture's page in the Package Manager. Then install the AI skills again, if you use them."
            : "This project has a copy of its own: put the new one in its place. Then install the AI skills again, if you use them.";

        // For all projects of who uses this computer.
        sealed class Notes : IUpdateNotes
        {
            const string Prefix = "Rupture.Updates.";

            public string Read(string name) => EditorPrefs.GetString(Prefix + name, string.Empty);

            public void Write(string name, string text) => EditorPrefs.SetString(Prefix + name, text);
        }
    }
}
