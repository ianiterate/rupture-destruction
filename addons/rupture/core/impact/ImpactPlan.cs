// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Rupture.Baked;

namespace Rupture.Editor
{
    /// <summary>
    /// What you are thinking of putting in the game: which building, how many, how finely cut, and how many come
    /// down at once. Hand it to <see cref="RuptureImpact.Forecast(ImpactPlan)"/> to read what it would cost
    /// before you change anything. Only the building or <see cref="baked"/> is needed.
    /// </summary>
    public sealed partial class ImpactPlan
    {
        /// <summary>A building that is baked already. Used when there is no building from the scene; the settings that change the cut then do nothing.</summary>
        public BakedStructure baked;

        /// <summary>How many of them the level holds.</summary>
        public int copies = 1;
        /// <summary>How many of those come down at the same time.</summary>
        public int falling = 1;
        /// <summary>How many different buildings those copies are. Copies of one bake share its memory and its file; each different one adds its own.</summary>
        public int designs = 1;

        /// <summary>What if the pieces weighed about this much, kg. 0: as the building is set.</summary>
        public float pieceMass;
        /// <summary>What if one part broke into at most this many pieces. 0: as the building is set.</summary>
        public int maxPieces;
        /// <summary>What if the building's own material broke in this pattern. Null: as the material is set. Parts with a material of their own keep theirs.</summary>
        public FracturePattern? pattern;

        /// <summary>What if at most this many loose parts could move at once. 0: as the scene has it for the build target.</summary>
        public int maxBodies;

        /// <summary>The frame rate the game is to keep.</summary>
        public float targetFps = 60f;
        /// <summary>What a frame of the game takes without any breaking, ms. Below 0: not known, and half the frame is taken for it.</summary>
        public float gameMs = -1f;
        /// <summary>How many times slower the game's machine is than the one the forecast was measured on (an Apple M5 Pro). 0: <see cref="RuptureImpact.MachineFactor"/>.</summary>
        public float machine;
    }
}
