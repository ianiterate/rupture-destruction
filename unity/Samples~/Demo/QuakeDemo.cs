using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The earthquake scene: a low, a middling and a tall building on the same ground. Each answers at its own rate, so a slow
    /// earthquake brings down the tall one and a quick one the low one. Their Strain is on: the loads decide what falls.
    /// </summary>
    public class QuakeDemo : DemoStage
    {
        /// <summary>The earthquake: a <see cref="RuptureField"/> that waits until it is fired.</summary>
        [Header("The earthquake (1, 2, 3)")]
        [Tooltip("The earthquake: a Rupture Field that waits until it is fired.")]
        public RuptureField quake;
        /// <summary>The slow one: how hard, as a share of gravity, and how many shakes a second.</summary>
        [Tooltip("The slow one: how hard, as a share of gravity, and how many shakes a second.")]
        public Vector2 slow = new(0.2f, 1.3f);
        /// <summary>The quick one: how hard, as a share of gravity, and how many shakes a second.</summary>
        [Tooltip("The quick one: how hard, as a share of gravity, and how many shakes a second.")]
        public Vector2 quick = new(0.3f, 5f);
        /// <summary>The strong one: how hard, as a share of gravity, and how many shakes a second.</summary>
        [Tooltip("The strong one: how hard, as a share of gravity, and how many shakes a second.")]
        public Vector2 strong = new(0.6f, 3f);

        float felt;

        /// <inheritdoc />
        protected override string Keys => "1  A slow earthquake: the tall building goes\n2  A quick one: the low building goes\n3  A strong one: all three go\n4  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status
        {
            get
            {
                if (BakedBuilding.All.Count == 0) return "Not baked: press Bake on the Breakable Buildings";
                var lines = new List<string> { $"The ground shakes at {felt * 100f:0}% of gravity" };
                foreach (var building in BakedBuilding.All) lines.Add(building.Stress > 0f ? $"{building.name}: its hardest worked part carries {building.Stress * 100f:0}% of what it can" : $"{building.name}: not shaken yet");
                return string.Join("\n", lines);
            }
        }

        /// <summary>Shakes the ground.</summary>
        /// <param name="how">How hard, as a share of gravity, and how many shakes a second.</param>
        public void Shake(Vector2 how)
        {
            if (!quake) return;
            (quake.shake, quake.shakeRate) = (how.x, how.y);
            quake.Fire();
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            // The camera stands on the ground too. This one call says how that goes, for a game to use as it likes.
            Vector3 shaking = RuptureField.ShakingAt(lookAt);
            felt = Mathf.Max(shaking.magnitude / 9.81f, Mathf.Lerp(felt, 0f, 2f * Time.deltaTime));
            if (!View || !quake) return;
            float turns = 2f * Mathf.PI * Mathf.Max(0.1f, quake.shakeRate);
            View.transform.position -= shaking / (turns * turns);
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) Shake(slow);
            else if (key == 2) Shake(quick);
            else if (key == 3) Shake(strong);
            else if (key == 4)
            {
                if (quake) quake.Stop();
                RuptureManager.RestoreAll();
            }
        }
    }
}
