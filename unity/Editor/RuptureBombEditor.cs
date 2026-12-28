using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureBomb"/>: how far it reaches, and a button that sets it off.</summary>
    [CustomEditor(typeof(RuptureBomb))]
    [CanEditMultipleObjects]
    sealed class RuptureBombEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void BeforePlay() => Reach();

        /// <inheritdoc />
        private protected override void InPlay()
        {
            Reach();
            if (GUILayout.Button(new GUIContent("Explode", "Set it off now."))) ((RuptureBomb)target).Explode();
        }

        void Reach() =>
            EditorGUILayout.LabelField(new GUIContent("Reach", "How far the blast reaches with this energy, or the radius set under Options."), new GUIContent($"{((RuptureBomb)target).Radius:0.0} m"));
    }
}
