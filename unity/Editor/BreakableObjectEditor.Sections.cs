using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The Inspector's sections fold away, and in play it shows the object's state with buttons to try it.
    public partial class BreakableObjectEditor
    {
        // The two sections everyone sets are open to begin with; the rest wait folded, and stay as left.
        static bool Open(string heading)
        {
            string key = "Rupture.Section." + heading;
            bool was = EditorPrefs.GetBool(key, heading == "What it is made of" || heading == "How it breaks");
            bool open = EditorGUILayout.Foldout(was, heading, true, EditorStyles.foldoutHeader);
            if (open != was) EditorPrefs.SetBool(key, open);
            return open;
        }

        /// <inheritdoc />
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        void PlaySection()
        {
            if (!Application.isPlaying || serializedObject.isEditingMultipleObjects) return;
            var b = Breakable;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("In play", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("State", b.IsBroken ? $"Broken, {b.Pieces.Count} loose" : "Whole");
            if (!b.IsBroken && b.Temperature > HeatLimits.Cold + 1f) EditorGUILayout.LabelField("Temperature", $"{b.Temperature:0} degrees C, {b.StrengthLeft * 100f:0}% of its strength left");
            if (b.damageAddsUp && !b.IsBroken)
            {
                Rect bar = EditorGUILayout.GetControlRect();
                EditorGUI.ProgressBar(bar, b.DamageShare, $"Damage {b.DamageShare * 100f:0}%");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(b.IsBroken))
                    if (GUILayout.Button(new GUIContent("Break", "Break it now, from its middle."))) b.Break(b.transform.position, Vector3.zero);
                if (GUILayout.Button(new GUIContent("Restore", "Put it back whole."))) b.Restore();
            }
        }
    }
}
