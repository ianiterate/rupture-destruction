using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The impact line in a building's Inspector.
    public static partial class RuptureGUI
    {
        static Object impactOf;
        static string impactKey;
        static ImpactReport impact;
        static int impactCopies;
        static double impactCounted = double.NegativeInfinity;

        /// <summary>What a baked building costs, as one line with a button that opens the Impact window. Nothing is drawn without a bake, or in play.</summary>
        /// <param name="building">The building it was baked from, or null.</param>
        /// <param name="baked">The baked building.</param>
        public static void ImpactLine(BreakableBuilding building, BakedStructure baked)
        {
            if (!baked || Application.isPlaying) return;
            // (Counting looks through the scene: once a second is enough.)
            if (impactOf != baked || EditorApplication.timeSinceStartup - impactCounted > 1.0)
            {
                impactCopies = Mathf.Max(1, RuptureImpact.CopiesInScene(building, baked));
                impactCounted = EditorApplication.timeSinceStartup;
            }
            int copies = impactCopies;
            string key = $"{copies}/{baked.pieceCount}/{RuptureImpact.MachineFactor}/{BakedBuilding.MaxBodies}";
            if (impactOf != baked || impactKey != key)
            {
                impactOf = baked;
                impactKey = key;
                impact = RuptureImpact.Forecast(new ImpactPlan { baked = baked, copies = copies });
            }
            if (impact == null) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                string many = copies > 1 ? $" for the {copies} in the scene" : string.Empty;
                EditorGUILayout.HelpBox(
                    $"Impact: one coming down adds about {ImpactText.Ms(impact.FrameMs)} to a frame, {ImpactText.Ms(impact.WorstFrameMs)} to the slowest. {ImpactText.Mb(impact.MemoryMb)} of memory{many}. {ImpactText.Most(impact)}",
                    MessageOf(impact.Verdict));
                if (GUILayout.Button(new GUIContent("More", "Opens Window > Rupture > Impact on this building, to try other numbers."), GUILayout.Width(50f), GUILayout.Height(38f))) RuptureImpactWindow.Open(building, baked);
            }
        }

        internal static MessageType MessageOf(ImpactVerdict verdict) => verdict switch
        {
            ImpactVerdict.TooHeavy => MessageType.Error,
            ImpactVerdict.Stutters => MessageType.Warning,
            _ => MessageType.Info,
        };
    }
}
