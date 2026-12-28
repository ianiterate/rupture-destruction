using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The tower scene: a twelve-storey tower of columns, floor plates, wall panels and glass, baked. A
    /// wrecking ball thrown through it takes out a band of its columns and what stands above comes down; two
    /// demolition charges inside it take out the storeys round them and the rest falls; or it is brought
    /// down on command, and put back.
    /// </summary>
    public class TowerDemo : DemoStage
    {
        /// <summary>The wrecking ball's mass, kg.</summary>
        [Header("Wrecking ball (1)")]
        [Tooltip("The wrecking ball's mass, kg.")]
        public float ballMass = 60000f;
        /// <summary>The wrecking ball's radius, m.</summary>
        [Tooltip("The wrecking ball's radius, m.")]
        public float ballRadius = 1.4f;
        /// <summary>How fast it is thrown, m/s.</summary>
        [Tooltip("How fast it is thrown, m/s.")]
        public float ballSpeed = 32f;
        /// <summary>Drawn on the ball.</summary>
        [Tooltip("Drawn on the ball.")]
        public Material ballMaterial;

        /// <summary>How long the collapse on command takes, s.</summary>
        [Header("Collapse (2, 3)")]
        [Tooltip("How long the collapse on command takes, s.")]
        public float seconds = 2.5f;

        /// <summary>The energy of each of the two charges key 5 sets off inside the tower, J.</summary>
        [Header("Charges (5)")]
        [Tooltip("The energy of each of the two charges key 5 sets off inside the tower, J.")]
        public float chargeEnergy = 2.4e8f;

        BakedBuilding building;
        Light flash;
        float flashLeft;

        /// <inheritdoc />
        protected override string Keys => "1  Throw a wrecking ball at the mouse\n2  Bring it down from the bottom up\n3  Bring it down from the top\n4  Put it back\n5  Set off two demolition charges inside it\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => building ? $"Standing: {building.StandingShare:P0} of {building.PieceCount} pieces" : "Not baked: press Bake on the Breakable Building";

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            building = FindAnyObjectByType<BakedBuilding>();
        }

        /// <summary>Throws a wrecking ball from the camera at a point.</summary>
        /// <param name="target">The point to throw it at, world space.</param>
        /// <returns>The ball's body.</returns>
        public Rigidbody ThrowAt(Vector3 target)
        {
            var from = View.transform.position;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Wrecking ball";
            ball.transform.localScale = Vector3.one * (ballRadius * 2f);
            ball.transform.position = from + (target - from).normalized * (ballRadius + 1f);
            if (ballMaterial) ball.GetComponent<Renderer>().sharedMaterial = ballMaterial;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = ballMass;
            // Thrown to arrive there: the drop on the way is made up for.
            float time = Vector3.Distance(target, ball.transform.position) / Mathf.Max(1f, ballSpeed);
            body.linearVelocity = (target - ball.transform.position) / time - Physics.gravity * (0.5f * time);
            ball.AddComponent<RuptureProjectile>();
            Destroy(ball, 15f);
            return body;
        }

        /// <summary>
        /// Sets off two demolition charges inside the tower, low down and below its middle. They take out the
        /// storeys round them, and what stands above falls because nothing holds it up any more.
        /// </summary>
        public void Charge()
        {
            var bounds = building.WorldBounds;
            var foot = bounds.center;
            foot.y = bounds.min.y + bounds.size.y * 0.15f;
            RuptureBlast.At(foot, chargeEnergy);
            RuptureBlast.At(foot + Vector3.up * (bounds.size.y * 0.28f), chargeEnergy);
            if (!flash)
            {
                flash = new GameObject("Charge flash").AddComponent<Light>();
                flash.type = LightType.Point; flash.range = 40f; flash.color = new Color(1f, 0.8f, 0.5f);
            }
            flash.transform.position = foot + Vector3.back * (building.WorldBounds.extents.z + 1.5f);
            flashLeft = 0.35f;
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (!flash) return;
            flashLeft -= Time.deltaTime;
            flash.intensity = Mathf.Max(0f, flashLeft / 0.35f) * 400f;
            flash.enabled = flashLeft > 0f;
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) ThrowAt(UnderMouse());
            else if (key == 2 && building) building.Collapse(1f, seconds, CollapseOrder.BottomUp);
            else if (key == 3 && building) building.Collapse(1f, seconds, CollapseOrder.TopDown);
            else if (key == 4) BakedBuilding.RestoreAll();
            else if (key == 5 && building) Charge();
        }
    }
}
