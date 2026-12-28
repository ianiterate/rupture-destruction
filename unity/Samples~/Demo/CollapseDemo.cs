using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// A baked building brought down on command with <see cref="BakedBuilding.Collapse"/>, in three orders, and
    /// put back with <see cref="BakedBuilding.RestoreAll"/>. The building in the scene is a Breakable Building;
    /// it is baked when Play is pressed, and a <see cref="BakedBuilding"/> plays the result.
    /// </summary>
    public class CollapseDemo : DemoStage
    {
        /// <summary>How long the collapse takes from the first piece to the last, seconds.</summary>
        [Header("Collapse")]
        [Tooltip("How long the collapse takes from the first piece to the last, seconds.")]
        public float seconds = 3f;

        BakedBuilding building;

        /// <inheritdoc />
        protected override string Keys => "1  Collapse from the bottom up\n2  Collapse from the top down\n3  Collapse the weakest pieces first\n4  Put it back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => building ? $"Standing: {building.StandingShare:P0} of the building" : "Not baked: press Bake on the Breakable Building";

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            building = FindAnyObjectByType<BakedBuilding>();
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (!building) return;
            switch (key)
            {
                case 1: building.Collapse(1f, seconds, CollapseOrder.BottomUp); break;
                case 2: building.Collapse(1f, seconds, CollapseOrder.TopDown); break;
                case 3: building.Collapse(1f, seconds, CollapseOrder.WeakestFirst); break;
                case 4: BakedBuilding.RestoreAll(); break;
                default: break;
            }
        }
    }
}
