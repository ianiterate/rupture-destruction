using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The heat scene: a fire under a steel frame, and a beam, a bracket, a column and a ball that sag and melt. Hold
    /// the mouse button for a hot laser.
    /// </summary>
    public class HeatDemo : DemoStage
    {
        /// <summary>The fire under the building.</summary>
        [Header("The fires (1, 2, 3)")]
        [Tooltip("The fire under the building.")]
        public RuptureHeater fire;
        /// <summary>The heaters of the single objects.</summary>
        [Tooltip("The heaters of the single objects.")]
        public RuptureHeater[] torches = System.Array.Empty<RuptureHeater>();
        /// <summary>How hot the laser is, degrees C.</summary>
        [Header("The laser (mouse)")]
        [Tooltip("How hot the laser is, degrees C.")]
        public float laser = 2500f;
        /// <summary>How far round the point it meets the laser heats, m.</summary>
        [Tooltip("How far round the point it meets the laser heats, m.")]
        public float laserRadius = 0.8f;

        /// <inheritdoc />
        protected override string Keys => "1  Light a fire under the steel frame\n2  Heat the beam, the bracket, the column and the ball\n3  Put all fires out\n4  Put everything back\nHold the mouse button  A hot laser";

        /// <inheritdoc />
        protected override string Status => BakedBuilding.All.Count > 0 ? $"Hottest part of the frame: {BakedBuilding.All[0].Hottest:0} degrees" : "Not baked: press Bake on the Breakable Building";

        /// <inheritdoc />
        protected override bool ClickFires => false;

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            Burn(false, false);
        }

        /// <summary>Lights the fires or puts them out.</summary>
        /// <param name="building">The one under the building.</param>
        /// <param name="objects">Those of the single objects.</param>
        public void Burn(bool building, bool objects)
        {
            if (fire) fire.enabled = building;
            foreach (var torch in torches) torch.enabled = objects;
        }

        // The laser is this one call, each physics step.
        void FixedUpdate()
        {
            if (Held && UnderMouse(out var hit)) RuptureHeat.At(hit.point, laserRadius, laser, Time.fixedDeltaTime);
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) Burn(true, torches.Length > 0 && torches[0].enabled);
            else if (key == 2) Burn(fire && fire.enabled, true);
            else if (key == 3) Burn(false, false);
            else if (key == 4)
            {
                Burn(false, false);
                RuptureManager.RestoreAll();
            }
        }
    }
}
