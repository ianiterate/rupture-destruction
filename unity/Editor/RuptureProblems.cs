using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Shows, in a component's own Inspector, what the scene check (<see cref="RuptureChecker"/>) finds wrong
    /// with that object, each with its Fix button: a problem is seen where it is made, not only in
    /// Window > Rupture > Scene Check.
    /// </summary>
    public static class RuptureProblems
    {
        const double Rest = 0.5;              // s between one check and the next

        static List<RuptureFinding> found;
        static int foundAt;
        static double checkedAt = double.NegativeInfinity;

        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.update += () =>
        {
            if (found == null || foundAt == SceneChanges.Count || EditorApplication.timeSinceStartup - checkedAt < Rest) return;
            found = null;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        };

        /// <summary>Draw what the scene check finds about these objects (a component, or its game object). Nothing is drawn when all is well, or in play.</summary>
        /// <param name="targets">The components the Inspector shows.</param>
        public static void Draw(Object[] targets)
        {
            if (Application.isPlaying || targets == null || targets.Length != 1 || !targets[0]) return;
            // The check looks through the scene: only after something changed, and at most twice a second (see Watch).
            if (found == null)
            {
                foundAt = SceneChanges.Count;
                found = RuptureChecker.Check();
                checkedAt = EditorApplication.timeSinceStartup;
            }

            var shown = ObjectOf(targets[0]);
            RuptureFinding fix = null;
            foreach (var one in found)
            {
                if (!one.About || ObjectOf(one.About) != shown) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox(one.Message, one.Error ? MessageType.Error : MessageType.Warning);
                    if (one.Fix != null && GUILayout.Button(new GUIContent("Fix", "Puts this right now. Undo takes it back."), GUILayout.Width(44f), GUILayout.Height(38f))) fix = one;
                }
            }

            if (fix == null) return;
            fix.Fix();
            found = null;
        }

        // The game object that a component is on; anything else itself.
        static Object ObjectOf(Object one) => one is Component part ? part.gameObject : one;
    }
}
