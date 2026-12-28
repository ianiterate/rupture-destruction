using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Window > Rupture > Scene Check: lists what <see cref="RuptureChecker"/> finds in the open scenes.</summary>
    public class RuptureCheckWindow : EditorWindow
    {
        List<RuptureFinding> found;
        Vector2 scroll;

        /// <summary>Open the window and check the scene.</summary>
        [MenuItem("Window/Rupture/Scene Check")]
        public static void Open()
        {
            var window = GetWindow<RuptureCheckWindow>("Rupture Check");
            window.found = RuptureChecker.Check();
            window.Show();
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Check Again", EditorStyles.toolbarButton, GUILayout.Width(90f))) found = RuptureChecker.Check();
                GUILayout.FlexibleSpace();
                if (found != null) GUILayout.Label(found.Count == 0 ? "Nothing found" : $"{found.Count} found", EditorStyles.miniLabel);
            }
            if (found == null) { EditorGUILayout.HelpBox("Press Check Again to look through the open scenes.", MessageType.Info); return; }
            if (found.Count == 0) { EditorGUILayout.HelpBox("Nothing found: everything Rupture looks for is set up to break.", MessageType.Info); return; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            RuptureFinding fixedNow = null;
            foreach (var f in found)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox(f.Message, f.Error ? MessageType.Error : MessageType.Warning);
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(64f)))
                    {
                        using (new EditorGUI.DisabledScope(!f.About))
                            if (GUILayout.Button("Select")) { Selection.activeObject = f.About; EditorGUIUtility.PingObject(f.About); }
                        if (f.Fix != null && GUILayout.Button("Fix")) fixedNow = f;
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            if (fixedNow == null) return;
            fixedNow.Fix();
            found = RuptureChecker.Check();
        }
    }
}
