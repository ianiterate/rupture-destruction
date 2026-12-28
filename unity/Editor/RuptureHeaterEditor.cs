using UnityEditor;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureHeater"/>: before the game plays, what it reaches, how soon that gives, and the slider that shows it.</summary>
    [CustomEditor(typeof(RuptureHeater))]
    [CanEditMultipleObjects]
    sealed class RuptureHeaterEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void BeforePlay()
        {
            HeatPreview.Slider();
            if (!((RuptureHeater)target).enabled) EditorGUILayout.HelpBox("It is switched off. While it is selected, the preview shows what it does once it is on.", MessageType.Info);
            var reached = HeatReach.Of((RuptureHeater)target);
            if (reached.Count == 0) EditorGUILayout.HelpBox("It reaches nothing that heat does anything to: a Baked Building, a Breakable Object or a Meltable Object.", MessageType.Info);
            foreach (var one in reached) EditorGUILayout.HelpBox(HeatReach.Describe(one), MessageType.None);
        }
    }
}
