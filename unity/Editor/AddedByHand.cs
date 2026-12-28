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

        static AddedByHand()
        {
            ObjectFactory.componentWasAdded -= Added;
            ObjectFactory.componentWasAdded += Added;
        }

        static void Added(Component component)
        {
            if (component is BreakableBuilding building) building.glassPieces = GlassPieces;
        }
    }
}
