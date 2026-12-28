using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Rupture's demo: one baked building, breakable crates and a pane, and three ways to break them. A wrecking
    /// ball (a real body on a hinge with a <see cref="RuptureProjectile"/>), a gun that fires heavy slugs (real
    /// bodies too), and <see cref="RuptureBlast.At(Vector3, float)"/> for an explosion. Read it as an example of each call.
    /// </summary>
    public class RuptureDemo : DemoStage
    {
        /// <summary>The ball: a Rigidbody with a Rupture Projectile, hinged to the crane's arm. Held up until released.</summary>
        [Header("Wrecking ball")]
        [Tooltip("The ball: a Rigidbody with a Rupture Projectile, hinged to the crane's arm. Held up until released.")]
        public Rigidbody ball;
        /// <summary>Where its chain hangs from.</summary>
        [Tooltip("Where its chain hangs from.")]
        public Transform chainTop;
        /// <summary>Draws the chain.</summary>
        [Tooltip("Draws the chain.")]
        public LineRenderer chain;

        /// <summary>Energy of the explosion, J (a rocket is a few MJ).</summary>
        [Header("Explosion")]
        [Tooltip("Energy of the explosion, J (a rocket is a few MJ).")]
        public float blastEnergy = 6e6f;
        /// <summary>A light that flashes where it goes off.</summary>
        [Tooltip("A light that flashes where it goes off.")]
        public Light flash;
        float flashLeft;

        BakedBuilding standing;

        /// <inheritdoc />
        protected override string Keys => "1  Release the wrecking ball\n2 / click  Fire a slug at the mouse\n3  Explosion at the mouse";

        /// <inheritdoc />
        protected override string Status => standing ? $"Standing: {standing.StandingShare:P0} of the building" : string.Empty;

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            if (ball) ball.isKinematic = true;
            standing = FindAnyObjectByType<BakedBuilding>();
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (flash)
            {
                flashLeft = Mathf.Max(0f, flashLeft - Time.deltaTime);
                flash.enabled = flashLeft > 0f;
                flash.intensity = 400f * flashLeft / 0.35f;
            }
        }

        void LateUpdate()
        {
            if (chain && chainTop && ball)
            {
                chain.positionCount = 2;
                chain.SetPosition(0, chainTop.position);
                chain.SetPosition(1, ball.position);
            }
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) ReleaseBall();
            else if (key == 2) Fire();
            else if (key == 3) Explode();
        }

        /// <summary>Lets the wrecking ball swing into the building.</summary>
        public void ReleaseBall()
        {
            if (ball && ball.isKinematic) ball.isKinematic = false;
        }

        /// <summary>Sets off an explosion where the mouse points (on the building or the ground).</summary>
        public void Explode() => ExplodeAt(UnderMouse());

        /// <summary>Sets off an explosion at a point.</summary>
        /// <param name="at">Where, world space.</param>
        public void ExplodeAt(Vector3 at)
        {
            RuptureBlast.At(at, blastEnergy);
            if (flash)
            {
                flash.transform.position = at + Vector3.up * 0.5f;
                flashLeft = 0.35f;
            }
        }
    }
}
