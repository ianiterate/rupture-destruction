using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The saved cut: a button that cuts now and saves the pieces, and a line that says where the object stands.
    public partial class BreakableObjectEditor
    {
        void BakedSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Saved cut", EditorStyles.boldLabel);
            serializedObject.Update();
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty(nameof(BreakableObject.baked)),
                new GUIContent("Saved Cut", "Its pieces cut here and saved, so nothing is cut when the scene starts. Press Save Cut to make or renew it."));
            serializedObject.ApplyModifiedProperties();
            CountSaved(out int saved, out int stale, out int cannot);
            if (cannot == targets.Length)
            {
                EditorGUILayout.HelpBox("A cut can be saved for a readable mesh on a Mesh Filter, or on a Skinned Mesh Renderer with bones and Skinned Cut set to Ahead.", MessageType.None);
                return;
            }

            TellSaved(saved, stale);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            using (new EditorGUILayout.HorizontalScope())
            {
                SaveButton();
                using (new EditorGUI.DisabledScope(saved == 0)) ForgetButton();
            }
        }

        // Of the objects selected: how many have a saved cut, how many of those are out of date, and how many cannot have one.
        void CountSaved(out int saved, out int stale, out int cannot)
        {
            saved = stale = cannot = 0;
            foreach (var t in targets)
            {
                var b = (BreakableObject)t;
                if (!b.Solid.CutSource(out var mesh, out _) || !mesh.isReadable) cannot++;
                else if (b.baked)
                {
                    saved++;
                    if (!BreakableObjectBaker.UpToDate(b)) stale++;
                }
            }
        }

        void TellSaved(int saved, int stale)
        {
            bool one = targets.Length == 1;
            if (stale > 0)
                EditorGUILayout.HelpBox(one
                    ? "The mesh, the scale or a cut setting has changed since the cut was saved, so in Play mode it breaks as it was saved. Press Save Cut."
                    : $"{stale} of these have changed since their cut was saved. Press Save Cut.", MessageType.Warning);
            else if (saved > 0 && one)
                EditorGUILayout.HelpBox($"{Breakable.baked.Count} pieces saved. Nothing is cut when the scene starts.", MessageType.None);
            else if (saved == 0)
                EditorGUILayout.HelpBox("Not saved: it is cut in play, in the background when the scene starts (Cut Ahead) or when struck. Save the cut to have nothing cut in play.", MessageType.None);
        }

        void SaveButton()
        {
            if (!GUILayout.Button(new GUIContent("Save Cut", "Cut it now, as the preview shows, and save the pieces beside its scene or prefab."))) return;
            foreach (var t in targets) BreakableObjectBaker.Bake((BreakableObject)t);
            GUIUtility.ExitGUI();
        }

        void ForgetButton()
        {
            if (!GUILayout.Button(new GUIContent("Forget", "Use no saved cut: it is cut in play again. The saved asset stays in the project."))) return;
            Undo.RecordObjects(targets, "Forget saved cut");
            foreach (var t in targets)
            {
                ((BreakableObject)t).baked = null;
                EditorUtility.SetDirty(t);
            }
        }
    }
}
