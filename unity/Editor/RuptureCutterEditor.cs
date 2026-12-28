using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureCutter"/>: with a button that cuts.</summary>
    [CustomEditor(typeof(RuptureCutter))]
    [CanEditMultipleObjects]
    sealed class RuptureCutterEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void InPlay()
        {
            if (GUILayout.Button(new GUIContent("Cut", "Cut everything its shape reaches, now."))) ((RuptureCutter)target).Cut();
        }
    }
}
