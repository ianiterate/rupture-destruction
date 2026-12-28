using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The loads of the selected baked building before the game plays (see <see cref="LoadTrial"/>), worked out on a hidden copy that
    /// has no objects. Parts can be taken away in the scene view, to see what the rest then carries.
    /// </summary>
    static class LoadPreview
    {
        static LoadTrial trial;
        static BakedBuilding source;
        static BakedStructure structure;
        static (float safety, float uneven, bool bending, float bendingSafety) made;

        /// <summary>Whether a click in the scene view takes a part away.</summary>
        internal static bool Picking { get; set; }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Drop;
            EditorApplication.playModeStateChanged += _ => Drop();
            SceneView.duringSceneGui += _ => Follow();
            SceneView.duringSceneGui += _ => Pick();
        }

        /// <summary>The loads of this building as it is set now, or null if they cannot be worked out.</summary>
        internal static LoadTrial Of(BakedBuilding building)
        {
            if (Application.isPlaying || !building || !building.structure || !building.strain) return null;
            var now = (building.safety, building.uneven, building.bending, building.bendingSafety);
            bool same = source == building && structure == building.structure;
            if (HasCopy && same && made.Equals(now)) return trial;
            // (Another setting: what was taken away stays away.)
            var gone = same && trial != null ? new List<int>(trial.Gone) : new List<int>();
            EndCopy();
            source = building; structure = building.structure; made = now;
            var holder = new GameObject("Rupture load preview") { hideFlags = HideFlags.HideAndDontSave };
            var copy = holder.AddComponent<BakedBuilding>();
            EditorUtility.CopySerialized(building, copy);
            trial = new LoadTrial(copy, gone);
            SceneView.RepaintAll();
            return trial;
        }

        /// <summary>The loads worked out for this building, or null: for drawing, which may not work them out.</summary>
        internal static LoadTrial Ready(BakedBuilding building) => HasCopy && source == building ? trial : null;

        static bool HasCopy => trial != null && trial.Copy;

        static void EndCopy()
        {
            if (HasCopy)
            {
                trial.Dispose();
                Object.DestroyImmediate(trial.Copy.gameObject);
            }

            trial = null;
        }

        static void Drop()
        {
            EndCopy();
            source = null; structure = null; Picking = false;
        }

        // Before anything is drawn: the loads of the building that is selected.
        static void Follow()
        {
            if (Event.current.type != EventType.Layout || !StrainView.Shown || !Selection.activeGameObject) return;
            Of(Selection.activeGameObject.GetComponent<BakedBuilding>());
        }

        static void Pick()
        {
            var e = Event.current;
            if (!Picking || !HasCopy || !source || Selection.activeGameObject != source.gameObject || e.alt) return;
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            if (e.type != EventType.MouseDown || e.button != 0) return;
            int hit = Under(HandleUtility.GUIPointToWorldRay(e.mousePosition));
            if (hit < 0) return;
            trial.Toggle(hit);
            SceneView.RepaintAll();
            e.Use();
        }

        /// <summary>The nearest element a ray meets, taken away or not, or -1.</summary>
        /// <param name="ray">The ray, in the world.</param>
        internal static int Under(Ray ray)
        {
            var to = source.transform.worldToLocalMatrix;
            return trial.Under(new Ray(to.MultiplyPoint3x4(ray.origin), to.MultiplyVector(ray.direction)));
        }
    }
}
