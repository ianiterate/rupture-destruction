using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture.Showcase.Setup
{
    /// <summary>
    /// Says what the testing hall still needs of the project, and sees to it at one click. It opens by itself when the hall is imported or its scene is
    /// opened and something is missing.
    /// </summary>
    sealed class SetupWindow : EditorWindow
    {
        const string Scene = "5e29bea4077e84abfb2388380d667acb", Asked = "Rupture.Showcase.Asked";
        const float Wide = 520f, High = 500f;

        [InitializeOnLoadMethod]
        static void Watch()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += (scene, _) => Look(scene);
            // (Once a session, unasked: right after the import, before its scripts can be compiled.)
            if (SessionState.GetBool(Asked, false) && !Needs.HasToStartAgain) return;
            SessionState.SetBool(Asked, true);
            EditorApplication.delayCall += Offer;
        }

        static void Look(Scene opened) { if (AssetDatabase.AssetPathToGUID(opened.path) == Scene) Offer(); }

        static void Offer() { if (!Needs.AreMet || Needs.HasToStartAgain) Open(); }

        [MenuItem("Window/Rupture/Testing Hall/Set Up")]
        static void Open()
        {
            var window = GetWindow<SetupWindow>(true, "Rupture: the testing hall");
            (window.minSize, window.maxSize) = (new Vector2(Wide, High), new Vector2(Wide, High));
        }

        void OnGUI()
        {
            var words = new GUIStyle(EditorStyles.label) { wordWrap = true };
            GUILayout.Space(8f);
            GUILayout.Label("What the testing hall needs of this project:", EditorStyles.boldLabel);
            GUILayout.Space(4f);
            foreach (var need in Needs.All)
            {
                bool met = need.IsMet();
                using var row = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(EditorGUIUtility.IconContent(met ? "TestPassed" : "console.warnicon.sml"), GUILayout.Width(22f), GUILayout.Height(20f));
                using var lines = new EditorGUILayout.VerticalScope();
                GUILayout.Label(need.What, EditorStyles.boldLabel);
                if (!met) GUILayout.Label(need.Why, words);
            }

            GUILayout.FlexibleSpace();
            if (!Needs.AreMet) Lacks(words);
            else if (Needs.HasToStartAgain) Waits(words);
            else Ready(words);
            GUILayout.Space(8f);
        }

        // (A package takes its time. The window shows it as it comes.)
        void OnInspectorUpdate() => Repaint();

        static void Lacks(GUIStyle words)
        {
            GUILayout.Label("Your own render pipeline and quality settings stay as they are.", words);
            using var able = new EditorGUI.DisabledScope(!Needs.CanBeMet);
            if (GUILayout.Button("Set all of it up", GUILayout.Height(32f))) Needs.MeetAll();
        }

        static void Waits(GUIStyle words)
        {
            GUILayout.Label("All of it is there. The Editor has to start again once, to listen to the Input System.", words);
            if (GUILayout.Button("Start the Editor again", GUILayout.Height(32f)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Needs.StartAgain();
        }

        static void Ready(GUIStyle words)
        {
            GUILayout.Label("All of it is there. Open the hall and press Play.", words);
            string path = AssetDatabase.GUIDToAssetPath(Scene);
            if (GUILayout.Button("Open the hall", GUILayout.Height(32f)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }
    }
}
