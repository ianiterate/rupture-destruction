using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture.Editor
{
    /// <summary>
    /// Bakes for you when a bake is missing: a building never baked is baked as Play starts, and one whose
    /// baked asset is gone (a sample just imported, a project moved to another Unity version, a file deleted)
    /// is baked again as its scene opens. Pressing Bake yourself is only needed after editing the pieces.
    /// </summary>
    [InitializeOnLoad]
    static class AutoBake
    {
        const string Key = "Rupture.AutoBake";

        /// <summary>Whether missing bakes are made without asking (Preferences > Rupture). On unless turned off.</summary>
        internal static bool On
        {
            get => EditorPrefs.GetBool(Key, true);
            set => EditorPrefs.SetBool(Key, value);
        }

        [SettingsProvider]
        static SettingsProvider Settings() => new("Preferences/Rupture", SettingsScope.User)
        {
            guiHandler = _ =>
            {
                EditorGUILayout.Space();
                On = EditorGUILayout.ToggleLeft(new GUIContent("Bake buildings whose bake is missing",
                    "A building never baked is baked as Play starts, and one whose baked asset is gone is baked again as its scene opens. Off: nothing is baked until you press Bake, and an unbaked building does not break in Play mode."), On);
            },
            keywords = new[] { "Rupture", "Bake", "Building" },
        };

        static AutoBake()
        {
            EditorSceneManager.sceneOpened += (scene, mode) => BakeMissing(scene, neverBakedToo: false);
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.ExitingEditMode) return;
                for (int i = 0; i < SceneManager.sceneCount; i++) BakeMissing(SceneManager.GetSceneAt(i), neverBakedToo: true);
            };
        }

        static void BakeMissing(Scene scene, bool neverBakedToo)
        {
            if (!On || !scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var building in root.GetComponentsInChildren<BreakableBuilding>(true)) if (!building.baked) BakeMissing(building, neverBakedToo);
        }

        static void BakeMissing(BreakableBuilding building, bool neverBakedToo)
        {
            // A reference to an asset that is not there (or cannot be read) is not null in the file.
            var reference = new SerializedObject(building).FindProperty(nameof(BreakableBuilding.baked));
            bool lost = PointsSomewhere(reference) || HasLostStructure(building);
            if (!lost && !neverBakedToo) return;
            try
            {
                var baked = BreakableBuildingBaker.Bake(building);
                Debug.Log($"Rupture: baked {building.name} ({baked.pieceCount} pieces), {(lost ? "its baked asset was missing" : "it had not been baked")}.", building);
                EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Rupture: could not bake {building.name}: {e.Message}", building);
            }
        }

        static bool HasLostStructure(BreakableBuilding building)
        {
            var player = building.GetComponent<Baked.BakedBuilding>();
            if (!player) return false;
            var structure = new SerializedObject(player).FindProperty("structure");
            return structure != null && !structure.objectReferenceValue && PointsSomewhere(structure);
        }

        // Whether a reference names an object, whether or not that object can be loaded.
        static bool PointsSomewhere(SerializedProperty reference) => reference.objectReferenceEntityIdValue.IsValid();
    }
}
