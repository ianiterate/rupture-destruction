using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The domino scene: a row of towers and one blow. A wrecking ball strikes the first near its top; it goes
    /// over against the second, which pushes the third, and so on. The scene holds one baked tower and this
    /// script stands copies of it beside it, which share its shapes.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // the copies are made before the tower itself wakes up
    public class DominoDemo : DemoStage
    {
        /// <summary>How many towers stand in the row.</summary>
        [Header("The row")]
        [Tooltip("How many towers stand in the row.")]
        public int count = 6;
        /// <summary>From the middle of one tower to the middle of the next, m. Too far apart they fall past each other.</summary>
        [Tooltip("From the middle of one tower to the middle of the next, m. Too far apart they fall past each other.")]
        public float apart = 8.5f;

        /// <summary>The wrecking ball's mass, kg.</summary>
        [Header("The blow (1, 2)")]
        [Tooltip("The wrecking ball's mass, kg.")]
        public float ballMass = 20000f;
        /// <summary>How fast it comes, m/s.</summary>
        [Tooltip("How fast it comes, m/s.")]
        public float ballSpeed = 14f;
        /// <summary>How high it strikes, as a share of the tower's height: lower down it takes a harder blow.</summary>
        [Range(0.1f, 0.95f), Tooltip("How high it strikes, as a share of the tower's height: lower down it takes a harder blow.")]
        public float strikesAt = 0.85f;
        /// <summary>Drawn on the ball.</summary>
        [Tooltip("Drawn on the ball.")]
        public Material ballMaterial;

        const float BallRadius = 1.1f;

        readonly List<BakedBuilding> row = new();
        Rigidbody ball;

        /// <inheritdoc />
        protected override string Keys => "1  Strike the first tower with a wrecking ball\n2  The same, with Push Share at 0\n3  Put them back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => row.Count > 0 ? $"Standing: {Standing} of {row.Count} towers" : "Not baked: press Bake on the Breakable Building";

        /// <summary>How many of the towers still stand.</summary>
        public int Standing
        {
            get
            {
                int standing = 0;
                foreach (var tower in row) if (tower.StandingShare > 0.5f) standing++;
                return standing;
            }
        }

        void Awake()
        {
            var first = FindAnyObjectByType<BakedBuilding>();
            if (!first) return;
            row.Add(first);
            for (int i = 1; i < count; i++)
            {
                var next = Instantiate(first, first.transform.position + Vector3.right * (i * apart), first.transform.rotation);
                next.name = $"{first.name} {i + 1}";
                row.Add(next);
            }
        }

        /// <summary>Sends the ball against the first tower.</summary>
        /// <param name="pushShare">How much of the push of a falling tower counts on the next: 1 all of it, 0 none.</param>
        public void Strike(float pushShare)
        {
            if (row.Count == 0) return;
            if (Standing < row.Count) BakedBuilding.RestoreAll();
            foreach (var tower in row) tower.pushShare = pushShare;
            if (ball) Destroy(ball.gameObject);
            var bounds = row[0].WorldBounds;
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Wrecking ball";
            sphere.transform.localScale = Vector3.one * (BallRadius * 2f);
            sphere.transform.position = new Vector3(bounds.min.x - 12f, bounds.min.y + bounds.size.y * strikesAt, bounds.center.z);
            if (ballMaterial) sphere.GetComponent<Renderer>().sharedMaterial = ballMaterial;
            ball = sphere.AddComponent<Rigidbody>();
            ball.mass = ballMass;
            ball.useGravity = false;   // it hangs from a crane that is not shown, until it strikes
            ball.linearVelocity = Vector3.right * ballSpeed;
            Destroy(sphere, 12f);
        }

        // The ball meets the wall: it gives the tower its push, and falls.
        void FixedUpdate()
        {
            if (!ball || ball.useGravity) return;
            var tower = row[0];
            if (ball.position.x + BallRadius < tower.WorldBounds.min.x) return;
            var way = ball.linearVelocity;
            // This is the whole of it: where it strikes, no weight, and its momentum over the time a blow counts.
            tower.Loaded(ball.position, 0f, ballMass * way / tower.BlowTime);
            tower.Break(ball.position, 1.5f, way * 0.3f, ball);
            ball.useGravity = true;
            ball.linearVelocity = way * -0.1f;
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) Strike(1f);
            else if (key == 2) Strike(0f);
            else if (key == 3) BakedBuilding.RestoreAll();
        }
    }
}
