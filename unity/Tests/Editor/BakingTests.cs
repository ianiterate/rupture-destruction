using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>
    /// Tests that bake buildings. A bake is an asset in the project: after every test those it made go again, and the folder
    /// with them if nothing else is in it.
    /// </summary>
    public abstract class BakingTests
    {
        // Kept in the session, not in a field: entering Play mode reloads the scripts and clears fields.
        const string BakedPaths = "Rupture.Tests.BakedPaths", Folder = "Assets/Rupture";

        [TearDown]
        public void RemoveWhatWasBaked()
        {
            Time.captureDeltaTime = 0f;
            foreach (string path in SessionState.GetString(BakedPaths, "").Split('|')) if (path.Length > 0) AssetDatabase.DeleteAsset(path);
            SessionState.EraseString(BakedPaths);
            if (AssetDatabase.IsValidFolder(Folder) && AssetDatabase.FindAssets("", new[] { Folder }).Length == 0) AssetDatabase.DeleteAsset(Folder);
        }

        protected static BakedStructure Bake(BreakableBuilding building)
        {
            var baked = BreakableBuildingBaker.Bake(building);
            SessionState.SetString(BakedPaths, SessionState.GetString(BakedPaths, "") + "|" + AssetDatabase.GetAssetPath(baked));
            return baked;
        }

        // The parts under an object as one building, of one material unless a part has its own.
        protected static BakedBuilding Bake(GameObject root, string material = "Concrete")
        {
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset(material);
            Bake(building);
            return root.GetComponent<BakedBuilding>();
        }
    }
}
