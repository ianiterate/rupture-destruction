using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The activator scene: a <see cref="RuptureActivator"/> is carried along a row of columns and a wall, and
    /// what its ball reaches breaks as it passes. Nothing strikes them: it is how a scripted event, a
    /// creature or a cutscene brings things down along a path.
    /// </summary>
    public class ActivatorDemo : DemoStage
    {
        /// <summary>The activator that is carried along.</summary>
        [Header("Activator")]
        [Tooltip("The activator that is carried along.")]
        public RuptureActivator activator;
        /// <summary>Where it starts, world space.</summary>
        [Tooltip("Where it starts, world space.")]
        public Vector3 from = new(-9f, 1.5f, 0f);
        /// <summary>Where it ends, world space.</summary>
        [Tooltip("Where it ends, world space.")]
        public Vector3 to = new(9f, 1.5f, 0f);
        /// <summary>How long the pass takes, s.</summary>
        [Tooltip("How long the pass takes, s.")]
        public float seconds = 3f;

        float started = -1f;

        /// <inheritdoc />
        protected override string Keys => "1  Carry the activator along the row\n2  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => activator ? $"Freed so far: {activator.Freed:0} kg" : string.Empty;

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            Park();
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (started < 0f || !activator) return;
            float t = (Time.time - started) / Mathf.Max(0.1f, seconds);
            activator.transform.position = Vector3.Lerp(from, to, t);
            if (t >= 1f) Park();
        }

        // Out of the way and switched off, so nothing breaks until it is carried along.
        void Park()
        {
            started = -1f;
            if (!activator) return;
            activator.enabled = false;
            activator.transform.position = from;
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1 && activator && started < 0f)
            {
                activator.transform.position = from;
                activator.enabled = true;
                started = Time.time;
            }
            else if (key == 2)
            {
                Park();
                BreakableObject.RestoreAll();
            }
        }
    }
}
