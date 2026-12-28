using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Cutting. Key 1 runs a <see cref="RuptureBlade"/> through the scene: the blade is a trigger with a
    /// kinematic body, moved here by script, and it slices every Breakable Object it passes through along its
    /// plane. Key 2 slices what is under the mouse from code with <see cref="BreakableObject.SliceSoon"/>.
    /// </summary>
    public class BladeDemo : DemoStage
    {
        /// <summary>The blade: a trigger collider, a kinematic Rigidbody and a Rupture Blade.</summary>
        [Header("Blade")]
        [Tooltip("The blade: a trigger collider, a kinematic Rigidbody and a Rupture Blade.")]
        public Rigidbody blade;
        /// <summary>Where the blade's pass ends, world space (it starts where it stands in the scene).</summary>
        [Tooltip("Where the blade's pass ends, world space (it starts where it stands in the scene).")]
        public Vector3 passTo = new(8f, 1.6f, 0f);
        /// <summary>The blade's speed, m/s.</summary>
        [Tooltip("The blade's speed, m/s.")]
        public float speed = 5f;

        Vector3 home;
        bool running;

        /// <inheritdoc />
        protected override string Keys => "1  Run the blade through\n2  Slice what is under the mouse, from code\n3  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            if (blade) home = blade.position;
        }

        void FixedUpdate()
        {
            if (!running || !blade) return;
            // A kinematic body is moved with MovePosition, so the triggers it passes through are noticed.
            Vector3 next = Vector3.MoveTowards(blade.position, passTo, speed * Time.fixedDeltaTime);
            blade.MovePosition(next);
            if (next == passTo) { running = false; blade.position = home; }
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1 && blade && !running) { blade.position = home; running = true; }
            else if (key == 2 && UnderMouse(out var hit))
            {
                // A cut through the point under the mouse, tilted a little so no two are alike. SliceSoon does the
                // cutting off the main thread; the two parts appear a frame or two later, each sliceable again.
                var breakable = hit.collider.GetComponentInParent<BreakableObject>();
                var normal = Quaternion.Euler(Random.Range(-25f, 25f), 0f, Random.Range(-25f, 25f)) * Vector3.up;
                if (breakable) breakable.SliceSoon(new Plane(normal, hit.point), 0.5f);
            }
            else if (key == 3) BreakableObject.RestoreAll();
        }
    }
}
