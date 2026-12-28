using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The part of the Baked Building inspector that shows its loads before the game plays (see <see cref="LoadPreview"/>).</summary>
    static class LoadPreviewPanel
    {
        public static void Draw(BakedBuilding building)
        {
            if (!building.structure) return;
            bool shown = EditorGUILayout.Toggle(new GUIContent(
                "Preview loads",
                "Colours the building in the Scene view by what each part carries: green no more than it was made for, yellow halfway to its limit, red at its limit or over. Outlined in white: taken away. Outlined in red: falls at once. The lines of materials and joints are left out meanwhile. No Play mode needed."), StrainView.Shown);
            if (shown != StrainView.Shown) { StrainView.Shown = shown; SceneView.RepaintAll(); }
            if (!shown) { LoadPreview.Picking = false; return; }
            var trial = LoadPreview.Of(building);
            if (trial == null) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                LoadPreview.Picking = GUILayout.Toggle(LoadPreview.Picking, new GUIContent(
                    "Take parts away",
                    "Click a column, wall or floor in the Scene view to take it away, and see what the others then carry. Click it again to put it back. Nothing in the scene changes."), "Button");
                using (new EditorGUI.DisabledScope(trial.Gone.Count == 0))
                    if (GUILayout.Button(new GUIContent("Put back", "The whole building again."))) { trial.Whole(); SceneView.RepaintAll(); }
            }
            EditorGUILayout.HelpBox(trial.Text(), trial.Over > 0 ? MessageType.Warning : MessageType.None);
        }
    }
}
