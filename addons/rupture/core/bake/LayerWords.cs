// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>What a setting of a layer in a wall (see BreakableLayers) means while it is left empty or at 0, for beside it in the inspector.</summary>
    static class LayerWords
    {
        /// <summary>What a thickness of 0 is.</summary>
        internal const string Rest = "0 = the rest of the wall";

        /// <summary>What no material is.</summary>
        internal const string NoMaterial = "None: breaks like concrete.";

        /// <summary>What no layout of its joints is.</summary>
        /// <param name="ofBrick">Whether the layer is of brick.</param>
        internal static string NoJoints(bool ofBrick) => ofBrick ? "None: bricks of 20 x 7 cm." : "None: irregular pieces.";
    }
}
