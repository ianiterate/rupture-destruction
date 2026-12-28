// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    /// <summary>How what carries more than it can wears down: the same for a column, for a beam that is bent and for steel that is hot.</summary>
    static class Wearing
    {
        /// <summary>The share of its life after which a part shows that it cracks.</summary>
        internal const float CrackAt = 0.3f;

        /// <summary>How much of its strength a part has lost by its end.</summary>
        internal const float Weakening = 0.3f;

        /// <summary>The least it lasts, s, however great the load.</summary>
        internal const float Quickest = 0.08f;

        /// <summary>Steps between one look and the next at what changes slowly.</summary>
        internal const int LookAgain = 12;

        /// <summary>Parts that give way in one step: the worst first, the rest a step later.</summary>
        internal const int MostAtOnce = 10;
    }
}
