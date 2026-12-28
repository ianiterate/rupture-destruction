using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Breakable Piece inspector: its settings, with one click on a ready-made material.</summary>
    [CustomEditor(typeof(BreakableElement))]
    [CanEditMultipleObjects]
    public class BreakableElementEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var material = serializedObject.FindProperty(nameof(BreakableElement.material));
            EditorGUILayout.PropertyField(material, new GUIContent("Made of", material.tooltip));
            RuptureGUI.PresetRow(material);
            var it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (it.name != "m_Script" && it.name != nameof(BreakableElement.material)) EditorGUILayout.PropertyField(it, true);
            serializedObject.ApplyModifiedProperties();
            if (((BreakableElement)target).GetComponentInParent<BreakableBuilding>() is { } building && building.baked)
                EditorGUILayout.HelpBox($"Bake {building.name} again for a change to take effect.", MessageType.None);
        }
    }
}
