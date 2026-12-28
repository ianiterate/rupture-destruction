using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture
{
    // The physics the benchmark measures in. The physics engine remembers what lay in it before, and that alone lets a
    // building come down another way: so every run gets new physics, with nothing in it but the stage.
    public partial class RuptureBenchmark
    {
        static int worlds;
        RuptureWorld ownWorld;   // the benchmark's own; none in a level that has a Rupture World

        void OpenWorld()
        {
            if (!RuptureWorld.Current)
            {
                // (In a scene of its own: what else is in the level stays where it is.)
                var apart = SceneManager.CreateScene($"Rupture Benchmark {++worlds}");
                var holder = new GameObject("Rupture World");
                SceneManager.MoveGameObjectToScene(holder, apart);
                SceneManager.MoveGameObjectToScene(stage.gameObject, apart);
                ownWorld = holder.AddComponent<RuptureWorld>();
                // The rubble field, when the level already has one, lies under what is broken here.
                if (RubbleField.Root) SceneManager.MoveGameObjectToScene(RubbleField.Root, apart);
            }
            RuptureWorld.Adopt(stage.gameObject);
        }

        void CloseWorld()
        {
            if (!ownWorld) return;
            // (Not while the level itself is going: then everything goes.)
            if (gameObject.scene.isLoaded)
            {
                if (RubbleField.Root) SceneManager.MoveGameObjectToScene(RubbleField.Root, gameObject.scene);
                ownWorld.Close();
            }
            ownWorld = null;
        }
    }
}
