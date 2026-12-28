using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a Rupture World: which objects of its scene will live in the physics world of its own.</summary>
    [CustomEditor(typeof(RuptureWorld))]
    public class RuptureWorldEditor : UnityEditor.Editor
    {
        static bool open;

        List<GameObject> moves;
        int countedAt;

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("The same blows give the same collapse, round after round. On Play the objects below move into a physics world of their own. Your own rays and overlaps then go through RuptureWorld.Physics, and what you make in play through RuptureWorld.Adopt.", MessageType.None);
            if (InScene<RuptureWorld>.All.Length > 1) EditorGUILayout.HelpBox("There is more than one Rupture World. Only the first one works.", MessageType.Warning);
            if (Application.isPlaying)
            {
                EditorGUILayout.LabelField("Bodies in it", $"{RuptureWorld.Bodies}");
                if (GUILayout.Button(new GUIContent("Renew", "A new physics world, as if the level had just been loaded."))) RuptureWorld.Renew();
                return;
            }
            if (moves == null || countedAt != SceneChanges.Count)
            {
                moves = ((RuptureWorld)target).Moves();
                countedAt = SceneChanges.Count;
            }

            open = EditorGUILayout.Foldout(open, $"{moves.Count} objects move into it", true);
            if (!open) return;
            using (new EditorGUI.DisabledScope(true))
                foreach (var go in moves) EditorGUILayout.ObjectField(go, typeof(GameObject), true);
        }
    }
}
