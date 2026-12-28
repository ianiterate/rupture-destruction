using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Inspector of Rupture's scene components (blade, bomb, activator, foundation box, wind, vortex, heater,
    /// recorder, sound, dust, projectile): what the scene check finds wrong with it at the top, its settings,
    /// what it does, and in play what it is doing. Those with something to try or to show add that in an
    /// Inspector of their own.
    /// </summary>
    [CustomEditor(typeof(RuptureComponent), true)]
    [CanEditMultipleObjects]
    public class RuptureComponentEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            RuptureProblems.Draw(targets);
            if (AboutFirst) About();
            serializedObject.Update();
            var it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (it.name != "m_Script" && Shows(it.name)) RuptureGUI.FieldWithUnit(it, AtZero(it.name));
            if (serializedObject.ApplyModifiedProperties()) SceneView.RepaintAll();
            if (!AboutFirst) About();
        }

        // What it does, and what there is to try or to see.
        void About()
        {
            if (targets.Length != 1) return;
            var one = (RuptureComponent)target;
            EditorGUILayout.Space();
            if (Application.isPlaying)
            {
                EditorGUILayout.LabelField("In play", EditorStyles.boldLabel);
                if (one.Status != null) EditorGUILayout.LabelField(one.Status);
                InPlay();
                return;
            }

            if (Says is { } says) EditorGUILayout.HelpBox(says, MessageType.None);
            BeforePlay();
        }

        /// <summary>Whether a setting is drawn: one that changes nothing, as the others are, need not be.</summary>
        /// <param name="setting">Its name in the component.</param>
        private protected virtual bool Shows(string setting) => true;

        /// <summary>What a setting means at 0, such as "off"; null when 0 is a number like any other.</summary>
        /// <param name="setting">Its name in the component.</param>
        private protected virtual string AtZero(string setting) => null;

        /// <summary>Whether what it does, and what there is to try, stands above its settings: for a component with many of them.</summary>
        private protected virtual bool AboutFirst => false;

        /// <summary>What it does as it is set, and what it waits for.</summary>
        private protected virtual string Says => ((RuptureComponent)target).Hint;

        /// <summary>What it shows of itself while the game does not play.</summary>
        private protected virtual void BeforePlay()
        {
        }

        /// <summary>Its buttons in play, to try it at once.</summary>
        private protected virtual void InPlay()
        {
        }
    }
}
