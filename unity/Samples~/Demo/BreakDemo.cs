using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Breakable Objects struck by slugs: the Column and Glass scenes. Each object has only a
    /// <see cref="BreakableObject"/> on it; a slug is a body with a <see cref="RuptureProjectile"/>. Key 1 breaks
    /// them from code with <see cref="BreakableObject.Break"/>, key 2 puts everything back with
    /// <see cref="BreakableObject.RestoreAll"/>.
    /// </summary>
    public class BreakDemo : DemoStage
    {
        /// <summary>The objects key 1 breaks.</summary>
        [Header("Break")]
        [Tooltip("The objects key 1 breaks.")]
        public BreakableObject[] targets = System.Array.Empty<BreakableObject>();
        /// <summary>What sets the objects apart, shown under the keys.</summary>
        [Tooltip("What sets the objects apart, shown under the keys.")]
        [TextArea] public string about = "";

        /// <inheritdoc />
        protected override string Keys => "Click  Fire a slug at the mouse\n1  Break them all from code\n2  Put them back";

        /// <inheritdoc />
        protected override string Status => about;

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1)
            {
                // Struck at its middle, from the camera's side: the pieces near that point are thrown with the velocity given.
                foreach (var target in targets)
                    if (target) target.Break(target.GetComponent<Renderer>().bounds.center, View.transform.forward * 6f, 50000f);
            }
            else if (key == 2) BreakableObject.RestoreAll();
        }
    }
}
