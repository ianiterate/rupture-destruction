using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The wind and vortex scene: columns are broken, then a <see cref="RuptureWind"/> blows the rubble along
    /// or a <see cref="RuptureVortex"/> draws it in and lifts it. Both only move bodies that are loose.
    /// </summary>
    public class ForcesDemo : DemoStage
    {
        /// <summary>The objects key 1 breaks.</summary>
        [Header("Forces")]
        [Tooltip("The objects key 1 breaks.")]
        public BreakableObject[] targets = System.Array.Empty<BreakableObject>();
        /// <summary>The wind key 2 switches.</summary>
        [Tooltip("The wind key 2 switches.")]
        public RuptureWind wind;
        /// <summary>The vortex key 3 switches.</summary>
        [Tooltip("The vortex key 3 switches.")]
        public RuptureVortex vortex;

        /// <inheritdoc />
        protected override string Keys => "1  Break the columns\n2  Wind on and off\n3  Vortex on and off\n4  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status =>
            $"Wind: {(wind && wind.enabled ? $"on, pushing {wind.Pushing} bodies" : "off")}\nVortex: {(vortex && vortex.enabled ? $"on, holding {vortex.Holding} bodies" : "off")}";

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            if (wind) wind.enabled = false;
            if (vortex) vortex.enabled = false;
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1)
            {
                foreach (var target in targets)
                    if (target) target.Break(target.GetComponent<Renderer>().bounds.center, Vector3.zero, 50000f);
            }
            else if (key == 2 && wind) wind.enabled = !wind.enabled;
            else if (key == 3 && vortex) vortex.enabled = !vortex.enabled;
            else if (key == 4) BreakableObject.RestoreAll();
        }
    }
}
