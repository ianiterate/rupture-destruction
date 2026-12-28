using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureActivator"/>: with a button that has it work once.</summary>
    [CustomEditor(typeof(RuptureActivator))]
    [CanEditMultipleObjects]
    sealed class RuptureActivatorEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void InPlay()
        {
            if (GUILayout.Button(new GUIContent("Work Now", "Break what its ball reaches, now."))) ((RuptureActivator)target).Work();
        }
    }
}
