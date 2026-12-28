using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Draws a <see cref="FractureStyle"/> with only the settings its pattern uses: rings and rays for Radial,
    /// the stretch for Splinters and Slabs, and so on. With several objects of different patterns selected,
    /// every setting shows.
    /// </summary>
    [CustomPropertyDrawer(typeof(FractureStyle))]
    public sealed class FractureStyleDrawer : PropertyDrawer
    {
        // The style's fields to draw, in order.
        static List<SerializedProperty> Rows(SerializedProperty style)
        {
            var rows = new List<SerializedProperty>();
            var pattern = style.FindPropertyRelative(nameof(FractureStyle.pattern));
            var axisMode = style.FindPropertyRelative(nameof(FractureStyle.axisMode));
            bool all = pattern.hasMultipleDifferentValues;
            var type = (FracturePattern)pattern.intValue;
            var p = style.Copy();
            var end = style.GetEndProperty();
            for (bool more = p.NextVisible(true); more && !SerializedProperty.EqualContents(p, end); more = p.NextVisible(false))
            {
                if (!all && !PatternRules.Shows(p.name, type)) continue;
                // The axis itself matters only when it is fixed.
                if (p.name == nameof(FractureStyle.axis) && !axisMode.hasMultipleDifferentValues && axisMode.intValue != (int)AxisMode.Fixed) continue;
                rows.Add(p.Copy());
            }
            return rows;
        }

        /// <inheritdoc />
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight, gap = EditorGUIUtility.standardVerticalSpacing;
            if (!property.isExpanded) return line;
            float height = line;
            foreach (var row in Rows(property)) height += gap + EditorGUI.GetPropertyHeight(row, true);
            return height;
        }

        /// <inheritdoc />
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight, gap = EditorGUIUtility.standardVerticalSpacing;
            var at = new Rect(position.x, position.y, position.width, line);
            property.isExpanded = EditorGUI.Foldout(at, property.isExpanded, label, true);
            if (!property.isExpanded) return;
            EditorGUI.indentLevel++;
            foreach (var row in Rows(property))
            {
                at.y += at.height + gap;
                at.height = EditorGUI.GetPropertyHeight(row, true);
                EditorGUI.PropertyField(at, row, true);
            }
            EditorGUI.indentLevel--;
        }
    }
}
