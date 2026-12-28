using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Takes a part of a building away without a blow, to see where its load goes.</summary>
    public sealed class TakeTool : HandTool
    {
        /// <summary>How much goes at once, m.</summary>
        [Range(0.1f, 2f)]
        [Tooltip("How much goes at once: all within this far of where it points, m.")]
        public float reach = 0.5f;

        /// <inheritdoc />
        internal override string Title => "Take away";

        /// <inheritdoc />
        internal override string Hint => "Click: that part is gone, and nothing pushed it";

        /// <inheritdoc />
        private protected override string[] First => new[] { nameof(reach) };

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            if (!aim.Met) return;
            foreach (var building in In.Buildings) building.Remove(aim.Point, reach);
        }
    }
}
