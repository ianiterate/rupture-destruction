using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureMaterial"/>: its numbers, and what heat does to it as a curve.</summary>
    [CustomEditor(typeof(RuptureMaterial))]
    [CanEditMultipleObjects]
    public class RuptureMaterialEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (targets.Length != 1) return;
            var limits = ((RuptureMaterial)target).Heat;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("What heat does to it", EditorStyles.boldLabel);
            float to = limits.Melts ? Mathf.Max(limits.melts, limits.fails) : limits.fails * 1.3f;
            var curve = new AnimationCurve();
            for (int i = 0; i <= 24; i++) curve.AddKey(new Keyframe(to * i / 24f, limits.StrengthAt(to * i / 24f)));
            for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.CurveField(new GUIContent("Strength left", "The share of its strength it has left (upright) against its temperature, degrees C (along)."), curve, new Color(1f, 0.5f, 0.15f), new Rect(0f, 0f, to, 1f), GUILayout.Height(48f));
            EditorGUILayout.HelpBox($"Softens from {limits.softens:0} degrees, gives way at {limits.fails:0}, {(limits.Melts ? $"melts from {limits.melts:0}" : "never melts")}. It takes on two thirds of a heat in {limits.seconds:0.#} s.", MessageType.None);
        }
    }
}
