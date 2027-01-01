using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What a component gets when a person adds it in the Editor, and not when a script does: what is good for a new
    /// building, and would change those that a game's own scripts make.
    /// </summary>
    [InitializeOnLoad]
    static class AddedByHand
    {
        /// <summary>Into how many parts a new building's panes are cut.</summary>
        internal const int GlassPieces = 20;

        /// <summary>Whether Loose Bricks Fall is on for a new building.</summary>
        const bool LooseBricksFall = true;

        static AddedByHand()
        {
            ObjectFactory.componentWasAdded -= Added;
            ObjectFactory.componentWasAdded += Added;
        }

        static void Added(Component component)
        {
            if (component is BreakableBuilding building) building.glassPieces = GlassPieces;
        }

        /// <summary>Bakes a building for a person who asked for that. At its first bake its brick rests on what is under it from then on.</summary>
        /// <param name="building">The building.</param>
        /// <returns>What was baked.</returns>
        internal static BakedStructure Bake(BreakableBuilding building)
        {
            bool isNew = !building.TryGetComponent<BakedBuilding>(out _);
            var baked = BreakableBuildingBaker.Bake(building);
            if (isNew) building.GetComponent<BakedBuilding>().looseBricksFall = LooseBricksFall;
            return baked;
        }
    }
}
