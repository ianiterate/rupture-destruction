using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture.Editor
{
    /// <summary>
    /// Says so in the Console when a build takes in a building that is not baked: in a build nothing bakes
    /// itself, so such a building would stand there and never break.
    /// </summary>
    sealed class BuildCheck : IProcessSceneWithReport
    {
        /// <inheritdoc />
        public int callbackOrder => 0;

        /// <inheritdoc />
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // (Also called as Play starts in the Editor, with no report: there buildings bake themselves.)
            if (report == null) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var building in root.GetComponentsInChildren<BreakableBuilding>(true))
                {
                    var player = building.GetComponent<Baked.BakedBuilding>();
                    if (player && player.structure) continue;
                    Debug.LogWarning($"Rupture: {building.name} in the scene {scene.name} is not baked, so in this build it will not break. Open the scene, press Bake on it and save the scene.", building);
                }
        }
    }
}
