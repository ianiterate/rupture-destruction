using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Inspector of a <see cref="MeltableObject"/>: its settings, what the heaters in the scene do to it with a preview of
    /// that before the game plays, and in play how hot and how strong it is.
    /// </summary>
    [CustomEditor(typeof(MeltableObject))]
    [CanEditMultipleObjects]
    public class MeltableObjectEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void BeforePlay()
        {
            var one = (MeltableObject)target;
            HeatPreview.Slider();
            if (HeatPreview.Seconds > 0f && HeatPreview.TryGetMelted(one, out float melted)) EditorGUILayout.LabelField("Melted in the preview", $"{melted * 100f:0}%");
            foreach (var heater in InScene<RuptureHeater>.All)
            {
                if (!heater) continue;
                foreach (var reached in HeatReach.Of(heater))
                    if (reached.what == one) EditorGUILayout.HelpBox($"In the heat of {heater.name}: {HeatReach.Describe(reached)}", MessageType.None);
            }
        }

        /// <inheritdoc />
        private protected override void InPlay()
        {
            if (GUILayout.Button(new GUIContent("Restore", "Put it back as it was: straight, cold and stiff."))) ((MeltableObject)target).Restore();
        }
    }
}
