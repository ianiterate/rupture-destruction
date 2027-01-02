using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // A number's unit, read from its tooltip and shown in the field: nobody has to hover to learn it is metres.
    public static partial class RuptureGUI
    {
        static readonly Regex Unit = new(@"(?:,\s*|\()(kJ/m3|m/s2|m/s|ms|m3|m|J|kg|seconds|degrees C|times a second|as a share of gravity|times its own weight)(?=[\s.):,]|$)", RegexOptions.Compiled, System.TimeSpan.FromMilliseconds(50));
        static GUIStyle unitStyle;

        /// <summary>The unit a tooltip names ("..., m." or "(m3)"), as shown in a field, or null.</summary>
        /// <param name="tooltip">The field's tooltip.</param>
        /// <returns>m, m/s, m/s², m³, J, kJ/m³, kg, s, ms, °C, Hz, g or × its weight; null when it names none.</returns>
        public static string UnitOf(string tooltip)
        {
            if (string.IsNullOrEmpty(tooltip)) return null;
            var m = Unit.Match(tooltip);
            if (!m.Success) return null;
            return m.Groups[1].Value switch
            {
                "seconds" => "s",
                "m3" => "m\u00b3",
                "m/s2" => "m/s\u00b2",
                "kJ/m3" => "kJ/m\u00b3",
                "degrees C" => "\u00b0C",
                "times a second" => "Hz",
                "as a share of gravity" => "g",
                "times its own weight" => "\u00d7 its weight",
                var u => u,
            };
        }

        /// <summary>Draw a property as Unity would, with its unit in grey at the right of a number field.</summary>
        /// <param name="property">The property to draw.</param>
        public static void FieldWithUnit(SerializedProperty property) => FieldWithUnit(property, null);

        // (With a word for what 0 means, such as "off": that stands there instead while it is 0.)
        internal static void FieldWithUnit(SerializedProperty property, string atZero)
        {
            EditorGUILayout.PropertyField(property, true);
            if (property.propertyType != SerializedPropertyType.Float && property.propertyType != SerializedPropertyType.Integer) return;
            // (A slider has its own small number box: no room.)
            string unit = property.tooltip.Contains("0 to") ? null : UnitOf(property.tooltip);
            if (atZero != null && property.propertyType == SerializedPropertyType.Float && !property.hasMultipleDifferentValues && Mathf.Approximately(property.floatValue, 0f)) unit = atZero;
            if (unit == null || Event.current.type != EventType.Repaint) return;
            Within(GUILayoutUtility.GetLastRect(), unit);
        }

        // Words in grey at the right end of a field.
        internal static void Within(Rect r, string unit)
        {
            if (Event.current.type != EventType.Repaint) return;
            unitStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.6f, 0.6f, 0.6f) } };
            // (With a heading above it, it is only the last line.)
            r.yMin = r.yMax - EditorGUIUtility.singleLineHeight;
            r.xMax -= 4f;
            unitStyle.Draw(r, unit, false, false, false, false);
        }
    }
}
