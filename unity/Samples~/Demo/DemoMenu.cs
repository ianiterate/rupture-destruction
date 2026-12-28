using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture.Samples
{
    /// <summary>
    /// The list of demo scenes: the `Rupture Demos` scene. Click one, or press the number of one of the first ten (0 for the tenth), and it opens; Esc in
    /// a demo comes back here. In a build, put this scene first in the build's scene list with the others
    /// after it; in the Editor the scenes are opened by their path, so nothing needs adding.
    /// </summary>
    public class DemoMenu : MonoBehaviour
    {
        /// <summary>The name of the scene that holds the list.</summary>
        public const string Scene = "Rupture Demos";

        /// <summary>One demo in the list.</summary>
        [System.Serializable]
        public class Entry
        {
            /// <summary>The scene, as a path from the folder of the list's own scene, without ".unity".</summary>
            [Tooltip("The scene, as a path from the folder of the list's own scene, without \".unity\".")]
            public string scene;
            /// <summary>The name shown.</summary>
            [Tooltip("The name shown.")]
            public string title;
            /// <summary>A line on what it shows.</summary>
            [Tooltip("A line on what it shows.")]
            public string about;
        }

        /// <summary>The demos, in the order listed.</summary>
        [Tooltip("The demos, in the order listed.")]
        public Entry[] entries = System.Array.Empty<Entry>();

        GUIStyle heading, button, line, panel;
        Texture2D shade;

        /// <summary>Whether the list of demos can be opened from a scene: it is in the build, or beside the scene in the project.</summary>
        /// <param name="from">The scene asking.</param>
        /// <returns>True if <see cref="Back"/> would open it.</returns>
        public static bool Exists(Scene from)
        {
    #if UNITY_EDITOR
            return System.IO.File.Exists(PathOf(from, Scene));
    #else
            return SceneUtility.GetBuildIndexByScenePath(PathOf(from, Scene)) >= 0;
    #endif
        }

        /// <summary>Open the list of demos.</summary>
        /// <param name="from">The scene left.</param>
        public static void Back(Scene from) => Load(PathOf(from, Scene));

        // A scene of the sample by its path: a demo scene lies in the sample's folder, in its Scenes folder, or in that of the shooting range.
        static string PathOf(Scene from, string scene)
        {
            string folder = System.IO.Path.GetDirectoryName(from.path)?.Replace('\\', '/') ?? string.Empty;
            foreach (string inner in new[] { "/Scenes", "/Range" })
                if (folder.EndsWith(inner, System.StringComparison.Ordinal)) folder = folder.Substring(0, folder.Length - inner.Length);
            return $"{folder}/{scene}.unity";
        }

        static void Load(string path)
        {
    #if UNITY_EDITOR
            // A sample scene is not in the build's scene list, so in the Editor it is loaded by its path.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
    #else
            SceneManager.LoadScene(path);
    #endif
        }

        /// <summary>Open one of the demos.</summary>
        /// <param name="index">Its place in <see cref="entries"/>, from 0.</param>
        public void Open(int index)
        {
            if (index >= 0 && index < entries.Length) Load(PathOf(gameObject.scene, entries[index].scene));
        }

        void Update()
        {
            // (The tenth is on 0, as on the keyboard's row of numbers.)
            for (int i = 0; i < entries.Length && i < 10; i++)
                if (DemoInput.Pressed((i + 1) % 10)) Open(i);
        }

        void OnDestroy()
        {
            if (shade) Destroy(shade);
        }

        void OnGUI()
        {
            heading ??= new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            button ??= new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 8, 8) };
            line ??= new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, normal = { textColor = new Color(0.86f, 0.88f, 0.9f) } };
            if (!shade)
            {
                shade = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                shade.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.09f, 0.82f));
                shade.Apply();
                panel = new GUIStyle { normal = { background = shade } };
            }
            // Rows as tall as the window allows, so a long list still fits.
            const float width = 820f, gap = 6f;
            float row = Mathf.Clamp((Screen.height - 190f) / Mathf.Max(1, entries.Length) - gap, 24f, 44f);
            button.fontSize = row < 34f ? 15 : 18;
            float height = entries.Length * (row + gap) + 100f;
            float x = (Screen.width - width) * 0.5f, y = Mathf.Max(24f, (Screen.height - height) * 0.5f);
            GUI.Box(new Rect(x - 28f, y - 22f, width + 56f, height + 44f), GUIContent.none, panel);
            GUI.Label(new Rect(x, y, width, 46f), "Rupture demos", heading);
            GUI.Label(new Rect(x, y + 48f, width, 26f), "Click a demo, or press the number of one of the first ten. In a demo, Esc comes back here.", line);
            y += 92f;
            for (int i = 0; i < entries.Length; i++)
            {
                // (The first ten have a number key.)
                string key = i < 10 ? ((i + 1) % 10).ToString(System.Globalization.CultureInfo.InvariantCulture) : " ";
                if (GUI.Button(new Rect(x, y, 250f, row), $"{key}   {entries[i].title}", button)) Open(i);
                GUI.Label(new Rect(x + 266f, y + (row - 22f) * 0.5f, width - 266f, row), entries[i].about, line);
                y += row + gap;
            }
        }
    }
}
