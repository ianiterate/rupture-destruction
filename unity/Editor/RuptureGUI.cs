using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Shared inspector pieces: the row of ready-made materials, and the colour each material is shown in.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "S101", Justification = "Named like Unity's own EditorGUI and GUILayout.")]
    public static partial class RuptureGUI
    {
        const float Margins = 40f;  // of an Inspector, both sides and its scroll bar

        static readonly string[] Presets = { "Concrete", "Brick", "Glass", "Timber", "Steel" };

        static readonly Color ConcreteColour = new(0.75f, 0.75f, 0.72f), BrickColour = new(0.78f, 0.36f, 0.25f), GlassColour = new(0.45f, 0.85f, 1f),
            TimberColour = new(0.9f, 0.65f, 0.3f), SteelColour = new(0.45f, 0.55f, 0.95f);

        /// <summary>
        /// A row of buttons, one per ready-made material, under a <see cref="RuptureMaterial"/> field: a click
        /// sets the field. Returns whether it changed.
        /// </summary>
        public static bool PresetRow(SerializedProperty property)
        {
            bool changed = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                // (In a narrow Inspector the row begins at the left: under the field it would be cut off.)
                float needed = EditorGUIUtility.labelWidth + 2f + Margins;
                foreach (string name in Presets) needed += EditorStyles.miniButtonMid.CalcSize(new GUIContent(name)).x;
                if (needed <= EditorGUIUtility.currentViewWidth) GUILayout.Space(EditorGUIUtility.labelWidth + 2f);
                for (int i = 0; i < Presets.Length; i++)
                {
                    var preset = BreakableBuildingBaker.Preset(Presets[i]);
                    if (!preset) continue;
                    var style = i == 0 ? EditorStyles.miniButtonLeft : i == Presets.Length - 1 ? EditorStyles.miniButtonRight : EditorStyles.miniButtonMid;
                    bool on = property.objectReferenceValue == preset;
                    var was = GUI.backgroundColor;
                    GUI.backgroundColor = Color.Lerp(Color.white, ColourOf(preset), 0.6f);
                    if (GUILayout.Toggle(on, Presets[i], style) && !on)
                    {
                        property.objectReferenceValue = preset;
                        changed = true;
                    }

                    GUI.backgroundColor = was;
                }
            }

            if (changed) property.serializedObject.ApplyModifiedProperties();
            return changed;
        }

        /// <summary>The colour a Rupture material is shown in: the ready-made ones by name, any other by its behaviour.</summary>
        public static Color ColourOf(RuptureMaterial material)
        {
            if (!material) return ConcreteColour;
            return material.name switch
            {
                "Concrete" => ConcreteColour,
                "Brick" => BrickColour,
                "Glass" => GlassColour,
                "Timber" => TimberColour,
                "Steel" => SteelColour,
                _ => ColourOf(material.behaviour),
            };
        }

        static Color ColourOf(BreakBehaviour behaviour) => behaviour switch
        {
            BreakBehaviour.Masonry => BrickColour,
            BreakBehaviour.Glass => GlassColour,
            BreakBehaviour.Fibrous => TimberColour,
            BreakBehaviour.Ductile => SteelColour,
            _ => ConcreteColour,
        };
    }
}
