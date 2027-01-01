using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Draws one layer of a <see cref="BreakableLayers"/>, and in grey what a setting means that is left empty or at 0.</summary>
    [CustomPropertyDrawer(typeof(WallLayer))]
    public sealed class WallLayerDrawer : PropertyDrawer
    {
        static float Line => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        /// <inheritdoc />
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            var end = property.GetEndProperty();
            var p = property.Copy();
            for (bool more = p.NextVisible(true); more && !SerializedProperty.EqualContents(p, end); more = p.NextVisible(false)) height += Line * (Below(property, p) == null ? 1 : 2);
            return height;
        }

        /// <inheritdoc />
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var at = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(at, property.isExpanded, label, true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            var end = property.GetEndProperty();
            var p = property.Copy();
            for (bool more = p.NextVisible(true); more && !SerializedProperty.EqualContents(p, end); more = p.NextVisible(false))
            {
                at.y += Line;
                EditorGUI.PropertyField(at, p);
                if (p.name == nameof(WallLayer.thickness)) RuptureGUI.Within(at, !p.hasMultipleDifferentValues && p.floatValue <= 0f ? LayerWords.Rest : "m");
                if (Below(property, p) is not { } says) continue;
                at.y += EditorGUIUtility.singleLineHeight;
                var under = at;
                under.xMin += EditorGUIUtility.labelWidth + 2f;
                int indent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;
                EditorGUI.LabelField(under, says, EditorStyles.miniLabel);
                EditorGUI.indentLevel = indent;
                at.y += EditorGUIUtility.standardVerticalSpacing;
            }

            EditorGUI.indentLevel--;
        }

        // What there is to say under a setting that is left empty.
        static string Below(SerializedProperty layer, SerializedProperty setting)
        {
            if (setting.propertyType != SerializedPropertyType.ObjectReference || setting.hasMultipleDifferentValues || setting.objectReferenceValue) return null;
            var material = layer.FindPropertyRelative(nameof(WallLayer.material)).objectReferenceValue as RuptureMaterial;
            return setting.name switch
            {
                nameof(WallLayer.material) => LayerWords.NoMaterial,
                nameof(WallLayer.joints) => LayerWords.NoJoints(material && material.behaviour == BreakBehaviour.Masonry),
                _ => null,
            };
        }
    }
}
