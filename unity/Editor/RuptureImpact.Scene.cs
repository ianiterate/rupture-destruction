using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // What the forecast asks of the Editor.
    public static partial class RuptureImpact
    {
        const string MachineKey = "Rupture.Impact.Machine";

        /// <summary>How many times slower the machine the game is made for is than an Apple M5 Pro, on which the forecast was measured. Kept on this computer; 1 until it is set. <see cref="MachineFrom"/> finds it from a benchmark.</summary>
        public static float MachineFactor
        {
            get
            {
                return EditorPrefs.GetFloat(MachineKey, 1f);
            }
            set
            {
                float factor = Mathf.Clamp(value, 0.1f, 50f);
                if (!Mathf.Approximately(factor, MachineFactor)) EditorPrefs.SetFloat(MachineKey, factor);
            }
        }

        /// <summary>The most loose parts that may move at once in the open scene.</summary>
        static int BodiesInScene => BakedBuilding.MaxBodies;

        /// <summary>What a building would cost as it is set now.</summary>
        /// <param name="building">The building in the scene. It need not be baked.</param>
        /// <param name="copies">How many of them the level holds.</param>
        /// <param name="falling">How many come down at the same time.</param>
        /// <returns>The forecast, or null if the building has no parts.</returns>
        public static ImpactReport Forecast(BreakableBuilding building, int copies = 1, int falling = 1) =>
            Forecast(new ImpactPlan { building = building, copies = copies, falling = falling });

        /// <summary>How many of a building stand in the open scenes: the copies that share its bake.</summary>
        /// <param name="building">The building, or null.</param>
        /// <param name="baked">Its bake, or null.</param>
        /// <returns>The number of them, 0 if there is none.</returns>
        public static int CopiesInScene(BreakableBuilding building, BakedStructure baked)
        {
            if (!baked && building) baked = building.baked;
            if (!baked) return building ? 1 : 0;
            int count = 0;
            foreach (var other in Object.FindObjectsByType<BakedBuilding>()) if (other.structure == baked) count++;
            return count;
        }
    }
}
