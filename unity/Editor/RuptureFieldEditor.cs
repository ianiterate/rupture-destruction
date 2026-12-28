using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureField"/>: what it does in plain words, before the game plays the slider that shows it, and in play the buttons that set it off and stop it. Its settings come after that.</summary>
    [CustomEditor(typeof(RuptureField))]
    [CanEditMultipleObjects]
    sealed class RuptureFieldEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override bool Shows(string setting) => System.Array.Exists(targets, one => FieldRules.Shows(setting, (RuptureField)one));

        /// <inheritdoc />
        private protected override string AtZero(string setting) => FieldRules.AtZero(setting, (RuptureField)target);

        /// <inheritdoc />
        private protected override bool AboutFirst => true;

        /// <inheritdoc />
        private protected override string Says => $"{FieldWords.Of((RuptureField)target)}\n\n{((RuptureField)target).Hint}";

        /// <inheritdoc />
        private protected override void BeforePlay() => FieldPreview.Panel((RuptureField)target);

        // (For each one that is selected.)
        void OnSceneGUI()
        {
            if (Event.current.type == EventType.Repaint) FieldLines.Reach((RuptureField)target);
        }

        /// <inheritdoc />
        private protected override void InPlay()
        {
            var field = (RuptureField)target;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Fire", "Have it act now, from its beginning."))) field.Fire();
                using (new EditorGUI.DisabledScope(!field.Acting && !field.Waiting))
                    if (GUILayout.Button(new GUIContent("Stop", "Have it stop."))) field.Stop();
            }
        }
    }
}
